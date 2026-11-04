# TradingMonitor

**TradingMonitor** is a modular, extensible, and robust desktop application built with WPF and .NET, designed for real-time monitoring of trade directories, automated file ingestion, and extensible trade data processing via a dynamic plugin architecture.

---

## 🏗️ Architecture & Solution Structure

The solution follows clean architectural principles and is divided into three core layers:

```
TradingMonitor/
│
├── TradingMonitor.Domain/          # Core models, interfaces, and shared contracts
├── TradingMonitor.Infrastructure/  # Business logic, file processing, plugin management, and background services
└── TradingMonitor.UI/              # WPF presentation layer, view models, and real-time UI logging console
```

### 1. `TradingMonitor.Domain`
The foundational layer containing core business entities and contracts:
* **`TradeItem`**: The core data model representing an individual trade record.
* **`ITradeFileLoader`**: The primary contract interface that enables external developers to build custom file parsers and create custom plugins.

### 2. `TradingMonitor.Infrastructure`
Implements the heavy lifting, background automation, and plugin management:
* **`TradeDirectoryProcessor`**: Scans the unprocessed directory, verifies file readiness (handling write locks and retries), resolves compatible loaders, processes trade items, and manages file routing (moving successfully processed files to `Processed` and corrupted or failed files to `Quarantine`).
* **`PluginManager` (`IPluginManager`)**: Manages the lifecycle of external plugins. It isolates assemblies using `PluginLoadContext`, dynamically discovers and loads `.dll` files at runtime, and maps file extensions to their corresponding `ITradeFileLoader` implementations.
* **Background Monitoring**: Operates via `BackgroundMonitorService`, which periodically monitors a specific directory with a specific interval that can be dynamically configured through the user interface.
* **Configuration & Settings**: Utilizes the .NET **Options Pattern** (`IOptions` / `IOptionsMonitor`) alongside dedicated settings classes (`DirectorySettings`, `MonitorSettings`, `ProcessorSettings`, `PluginsSettings`) supporting live configuration reloading and atomic persistence.

### 3. `TradingMonitor.UI`
The presentation layer built with WPF:
* **Dynamic Data Grid**: Dynamically displays loaded trade items in real time.
* **UI Log Console**: A centralized console window for outputting diagnostic messages from across the entire application (`UiLoggerProvider`).
* **Settings & Customization**: Features option configuration panels allowing users to manage application settings directly.

### 4. `TradingMonitor.Infrastructure.Tests`
* **Tests for the infrastructure layer, including unit tests for `TradeDirectoryProcessor` and `PluginManager`, ensuring robust file processing and plugin management.
---

## 🚀 Core Features & Mechanisms

* **Extensible Plugin Ecosystem**: Third-party developers can create custom parsers by building a DLL, installing the NuGet package via `dotnet add package TradingMonitor.Domain`, and creating a class implementing the required contract.
* **Robust File Lifecycle & Quarantine**: Implements atomic file handling, access retry policies for files still being written by external systems, and an automated quarantine mechanism for persistently failing files.
* **Isolated Assembly Loading**: Uses `PluginLoadContext` to allow safe loading and unloading of plugin assemblies without locking files or requiring application restarts.
* **Live Configuration Updates**: Thanks to `IOptionsMonitor`, changes made via the UI settings panel take effect immediately without restarting the service loop.
