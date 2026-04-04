# Brownie Unity Helper Toolkit

`com.brownie.helper` is a reusable runtime-focused Unity package for shared helpers, utilities, UI components, and gameplay support systems.

## Runtime Structure

```text
Runtime/
|-- Brownie.Helper.Runtime.asmdef
|-- Systems/
|   |-- Media/
|   |   `-- MediaManager.cs
|   `-- Pooling/
|       |-- FastObjectPool.cs
|       |-- FastPoolManager.cs
|       `-- Interfaces/
|           `-- IPoolable.cs
|-- UI/
|   `-- Components/
|       `-- PinchableScrollRect.cs
`-- Utilities/
    `-- Networking/
        `-- DownloadUtility.cs
```

## Folder Usage

### `Runtime/`
Contains build-safe package code only. Runtime stays focused on features that should ship with the game.

### `Brownie.Helper.Runtime.asmdef`
Assembly definition for the runtime package. Keeping it at the root makes dependency boundaries clear and keeps package compilation modular.

### `Systems/`
Feature-level runtime modules that coordinate workflows and own behavior across multiple utility calls or game interactions.

### `Systems/Media/`
Home for media-related orchestration such as downloads, sprite loading, caching, and local storage coordination. `MediaManager` fits here because it manages media lifecycle rather than acting as a small helper.

### `Systems/Pooling/`
Reusable pooling runtime system. This folder contains the pool implementation and the manager that coordinates pooled object usage across scenes and UI flows.

### `Systems/Pooling/Interfaces/`
Pooling-specific contracts. Keeping `IPoolable` and `IPool` close to the pooling system makes ownership and discoverability straightforward.

### `UI/`
Runtime UI behaviors and reusable visual components.

### `UI/Components/`
Drop-in UI components that extend Unity UI. `PinchableScrollRect` belongs here because it is a reusable `ScrollRect` specialization.

### `Utilities/`
Stateless or low-level support code used by systems and UI modules.

### `Utilities/Networking/`
Networking and download helpers. `DownloadUtility` fits here because it provides a focused utility function without broader feature ownership.

## Organization Rules

- Put orchestration and feature flows inside `Systems`.
- Put small reusable helper code inside `Utilities`.
- Put reusable runtime UI elements inside `UI`.
- Create new folders only when a module has enough code to justify its own space.
- Keep `Runtime` free from `Editor` scripts to preserve package clarity and build safety.
