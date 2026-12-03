# Getting Past UMA: Running a Console Title Natively on Discrete AMD RDNA Hardware

This document tells the engineering story of how we bridged the architectural gap between an **Xbox Series X (Unified Memory Architecture)** and a **discrete Windows PC GPU (AMD Radeon RX 9060 XT 16 GB + Ryzen 9 7950X)**—taking heavy open-world gameplay at `3440×1440` from **~86 ms/frame (~11 FPS)** with constant shader hitches down to **35–44 ms/frame native (97% GPU utilization)** and **30–50+ FPS with AMD Fluid Motion Frames (AFMF)**.

---

## 1. The Core Problem: Console UMA vs. Discrete PC GPUs

Modern consoles are built around **Unified Memory Architecture (UMA)**. On Xbox Series X, the CPU and GPU share the exact same physical GDDR6 memory pool:

- **Zero-copy sharing:** The CPU writes vertices, constants, indirect draw arguments, descriptor heaps, and streamed textures directly into memory that the GPU reads nanoseconds later—no PCIe bus, no staging copies, no upload heaps.
- **Arbitrary aliasing:** The same physical address can be treated as raw CPU memory, a structured buffer, a texture, and a descriptor table without formal D3D12 resource boundaries.
- **Fine-grained synchronization:** Console command processors execute low-overhead barriers and tiny command lists without Windows WDDM kernel-mode submission penalties.

On a discrete Windows PC, memory is split across PCIe:

| Dimension | Xbox Series X (UMA) | Discrete PC (RX 9060 XT + Windows 11) |
|---|---|---|
| Memory Pool | Shared unified RAM | Split: System RAM vs. 16 GB GDDR6 VRAM |
| CPU → GPU Visibility | Coherent / direct | Explicit copies over PCIe or slow BAR/shared reads |
| Resource State | Implicit / raw addresses | Strict D3D12 `ResourceBarrier` state tracking |
| Command Submission | Ultra-cheap user-mode ring | WDDM `ExecuteCommandLists` kernel overhead |
| Shaders | Pre-compiled console GCN/RDNA binary + DXIL | Must be translated to PC DXIL, then compiled by AMD's driver to RDNA4 ISA |

**The naive trap:** Leaving all title memory in shared system RAM lets the GPU see CPU writes directly, but forces every shader read across PCIe—resulting in **~86 ms/frame** in dense city scenes. Conversely, blindly copying everything to VRAM every frame saturates PCIe and blows past the 16 GB VRAM budget, causing **237–369 ms Windows paging spikes**.

---

## 2. Phase 1 — Virtualizing UMA with Selective VRAM Promotion

To get discrete-GPU bandwidth without breaking UMA semantics, we built a **card-resident shadow memory layer**:

### Selective VRAM Promotion (`64 KiB` Threshold)
- Buffers **≥ 64 KiB** are promoted into GPU-local `DEFAULT` VRAM (`~3,429` active buffers, `~563 MB` total in open-world gameplay), giving shaders full local GDDR6 bandwidth instead of crawling over PCIe.
- Smaller, short-lived, or high-churn allocations stay in shared memory where PCIe/BAR access is cheaper than shadow maintenance.
- **Why 64 KiB is the floor:** Testing down to `16 KiB` produced the exact same `3,429` promoted buffers because the engine sub-allocates smaller resources inside larger heaps.
- **What didn't work (2 GB BAR promotion):** Attempting to expand host-visible BAR staging to 2 GB pushed VRAM usage to **89.2% (`12.4 / 13.9 GB`)**, triggering catastrophic **237–369 ms** Windows WDDM VRAM paging stalls. Staying lean on VRAM was essential.

### Page-Level Dirty Tracking & Descriptor Virtualization
- **Write-watch / page epochs:** Rather than re-uploading entire buffers, the runtime tracks CPU writes at **4 KiB page granularity**, uploading only pages whose epoch advanced since the last GPU copy.
- **Descriptor virtualization:** Console descriptor heaps written directly by the CPU are translated into D3D12 shader-visible descriptor tables using:
  - **O(1) hash maps** (replacing `BTreeMap` lookups in the hot draw path)
  - **Per-thread lock-free view slabs**
  - **Detached table retention** (keeping descriptor table shadows alive until the GPU fence completes, preventing use-after-free corruption)

---

## 3. Phase 2 — Eliminating CPU Bottlenecks & Lock Contention

Once the GPU was reading from local VRAM, CPU-side shadow tracking and synchronization became a major bottleneck—especially on a 16-core, dual-CCD Ryzen 9 7950X.

### Lock-Free Refresh Pipeline (−6 to −9 ms/frame)
We overhauled the hot path between command-list recording and GPU submission:
1. **Targeted submission askings:** Each submission tracks only the specific pages referenced by its command lists instead of snapshotting the entire dirty page set.
2. **Lock-free `PageEpochs` radix table:** Replaced mutex-guarded epoch tables with atomic radix lookups and atomic `KEPT` flags.
3. **Lock-free shadow copy bitsets & SeqLock ranges:** Eliminated lock contention when multiple worker threads check or update shadowed buffer regions simultaneously.
4. **Single-lock zero-allocation scoped thread pool & reusable snapshots:** Removed per-frame heap allocations and `card_dirty` vector clones.

**Measured impact:** Open-world frame times dropped by **6–9 ms/frame** immediately (`60.0 → 51.0 ms` in heavy scenes, `61.2 → 53.2 ms` in dense city driving).

### `O(touched)` Dirty-Buffer Queue (−2.25 ms/frame)
Promoting buffers down to `64 KiB` improved GPU speed, but grew the tracked VRAM buffer table to **~3,551 buffers**. Scanning all 3,551 entries on every submission to find dirty copies cost **4.40 ms/frame** on the CPU.

- Replacing the full-table scan with an **`O(touched)` dirty queue** and address-filtered copy dispatch cut pre-submission shadow work in half:
  - `card_before`: **`4.40 ms → 2.15 ms`** (**−2.25 ms/frame**)
  - Open-world steady state: **`49.0 ms → 45.9 ms`**

### Lesson Learned: Cross-CCD Spin-Waiting Hurts
Spinning 10 worker threads to shave latency off front-end refreshes cut `refresh_front` from `8.25 → 7.05 ms`, but starved the main thread across the Ryzen 7950X's two CCDs—regressing `pre` from `2.00 → 4.00 ms` and net frame time from `43.7 → 45.6 ms`. Yielding cleanly beat aggressive spinning.

---

## 4. Phase 3 — Attacking the GPU-Side UMA Tax

With CPU overhead under control, we profiled the RX 9060 XT directly to see where GPU milliseconds were actually going.

### Disproving the ALU Hypothesis
Static analysis of the top frame-time shaders revealed that **22%–34% of all DXIL instructions** were legacy NaN-zero multiplication guards emitted to match console floating-point edge cases. It looked like an obvious ALU win.

We built an A/B experiment swapping **1,636 of 1,646 pipelines** to fast native multiplies—and frame time **regressed by `+1.44 ms`** (`63.7 → 65.1 ms`).

**Conclusion:** The RX 9060 XT was **memory-bandwidth and synchronization bound**, not ALU bound. Every real GPU win would have to come from cutting memory traffic, barriers, and submission bubbles.

### Barrier Coalescing (−7 ms/frame)
Console engines issue frequent, fine-grained resource transitions interleaved with state binds. Translating those 1:1 into D3D12 `ResourceBarrier` calls forced constant GPU pipeline flushes.
- **Fix:** Hold and coalesce `ResourceBarrier` transitions across state binds, emitting batched barriers only when a draw or dispatch actually consumes the resource.
- **Impact:** **~7 ms/frame** saved with identical rendering output.

### 256-Thread Tree-Reduction GPU Compare + AVX2 Host Hash (−1.3 ms/frame)
In a UMA title, the CPU can occasionally overwrite shadowed memory without triggering a clean hint. To catch silent modifications without stalling the pipeline, the runtime hashes candidate 4 KiB pages on the CPU and compares them against GPU-side hashes via a compute shader (`CARD_COMPARE`).

- **Optimization:** Rewrote `CARD_COMPARE` as a **256-thread tree-reduction multiply-free compute shader**, paired with a bit-exact **AVX2** host hashing routine (`torn::hash`).
- **Microbenchmark on RX 9060 XT:**
  - 1-piece compare: **`0.56 ms → 0.27 ms`** (**2.07× faster**)
  - 5-piece compare: **`0.58 ms → 0.31 ms`** (**1.87× faster**)
  - 64-piece compare: **`2.41 ms → 1.93 ms`** (**810 GB/s** effective throughput)
- **Live impact:** **−1.3 ms/frame** (`45.0 → 43.7 ms`).

### Command-List & Submission Coalescing (97% GPU Busy)
Even with joined command list parts (`JOIN_PARTS=32`, `JOIN_LISTS=160`), the runtime was still calling `ExecuteCommandLists` **~65 times per frame**, leaving `1.9 ms` of idle GPU bubbles between submissions.
- **Fix:** Coalesce consecutive `ExecuteCommandLists` calls across joined parts whenever command-list pointers are unique, dropping submissions from **~65 → ~20 calls/frame**.
- **Impact:**
  - `send` CPU time: **`1.20 → 0.90 ms`**
  - Submitting phases total: **`28.15 → 26.80 ms`**
  - GPU idle bubbles: **`1.9 → 1.3 ms`** (**97% GPU busy**)

---

## 5. Phase 4 — Visual Fidelity & Knowing What to Revert

Performance optimizations are only wins if the picture stays clean.

- **Fidelity fixes kept:**
  - Shadow-ray occlusion and sky-miss handling (eliminating white-dot artifacts in shaded areas)
  - Terrain page table and near-ground rendering fixes
  - `MipLODBias` clamping and wave uniformity optimizations
  - **`0.75` internal render scale** (`2580×1080` upscaled to `3440×1440` ultrawide), saving **4.5–6.4 ms/frame** while preserving sharp visuals
- **Optimization intentionally reverted:**
  - *Indirect clamp batch-keep* saved **~5.3 ms/frame** by keeping indirect draw argument clamp batches open across dispatches that didn't declare writes to the 20-byte argument record. However, real-world driving revealed occasional object and shader pop-in, so it was removed from the shipping preset in favor of visual stability.

---

## 6. Phase 5 — Eliminating First-Run Stutter & Packaging Larper AMD

Even after frame times dropped to 35–44 ms, a fresh install still felt choppy on first play because of **two-stage shader compilation**:

1. **Stage 1 (Xbox → PC DXIL Translation):** Translating console shader containers into valid PC DXIL on the CPU. Across the entire title, there are **28,255 shaders (~1.23 GB cached)**. Translating them on-demand during gameplay causes severe multi-hundred-millisecond stutters.
2. **Stage 2 (AMD D3D12 Driver PSO Compilation):** The first time a unique pipeline state object (PSO) is drawn, AMD's D3D12 driver compiles the DXIL into RDNA4 machine code and caches it in `%LOCALAPPDATA%\AMD\DxCache`.

### The Larper AMD Solution
We packaged the runtime and verified RDNA preset into **Larper AMD** (`LarperAMD.exe`), a portable zero-install Windows launcher:
- **Read-only game folder:** Users simply point `LarperAMD.exe` at their `game_scarlett_master.exe`. Game files are never modified; saves (`.\data\`) and caches (`.\cache\`) stay portable beside the launcher.
- **Automatic first-run shader pre-compilation:** On first launch, `LarperAMD.exe` automatically runs multi-core offline shader translation across the entire game directory (including cutscene shaders), displaying live progress and launching the game automatically when complete (with a **Skip & Launch Now** option that preserves partial progress).
- **60 FPS unlock & AFMF support:** Patches the title's 30 FPS clock to 60 Hz (`16.667 ms`) and pairs cleanly with **AMD Fluid Motion Frames (AFMF)** enabled on `bin\larper-runtime.exe`.

---

## Summary of Results

Hardware: **AMD Radeon RX 9060 XT (16 GB)** + **AMD Ryzen 9 7950X**, Windows 11, **`3440×1440` Borderless** (`0.75` internal render scale = `2580×1080`).

| Stage | Heavy Open-World Frame Time | Notes |
|---|---|---|
| Shared-memory / unoptimized baseline | ~86 ms (~11 FPS) | PCIe-bound buffer reads, frequent sync stalls |
| Card-resident VRAM shadows + descriptor opt | ~60 ms (~16–17 FPS) | Local GDDR6 bandwidth, but CPU lock-bound |
| Lock-free refresh + radix epochs + scoped pool | ~51 ms (~19–20 FPS) | −6 to −9 ms CPU overhead |
| `64 KiB` VRAM floor + `O(touched)` dirty queue | ~46 ms (~22 FPS) | `card_before` halved (`4.40 → 2.15 ms`) |
| 256-thread nomul GPU compare + AVX2 hash | ~43.7 ms (~23 FPS) | 810 GB/s compare throughput |
| Barrier & `ExecuteCommandLists` coalescing + `0.75` scale | **35–44 ms native (23–30 FPS)** | **97% GPU busy**, ~20 submits/frame |
| + **AMD Fluid Motion Frames (AFMF)** | **~30–50+ FPS displayed** | Smooth playable experience with clean visuals |
