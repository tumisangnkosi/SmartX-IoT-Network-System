# prog7312-2026-poe-summative-exam-nkosi-mmasebotsana

# Smart-X — Intelligent IoT Monitoring and Mesh Routing Platform

## PROG7312 — PoE: Smart-X Network Topology and Mesh Routing (Full Functioning App)
## Youtube Demo Video link: https://youtu.be/6TbOwZ4pOPc 

Smart-X is a web-based IoT management platform developed using ASP.NET Core, Blazor WebAssembly and C#. It supports sensor registration, telemetry ingestion, device command management, predictive action suggestions, network topology visualisation and mesh routing.

The final phase extends the system with AVL trees, weighted graphs, breadth-first search, minimum spanning trees and shortest-path routing.

## 1. Technologies Used

| Technology                | Purpose                                |
|---------------------------|----------------------------------------|
| .NET 10 / C#              | Backend services and shared algorithms |
| ASP.NET Core Minimal APIs | REST endpoints                         |
| Blazor WebAssembly        | Interactive frontend                   |
| SQLite                    | Application data persistence           |
| Entity Framework Core     | Database access and migrations         |
| Firebase Authentication   | User authentication and API protection |
| Git and GitHub            | Version control                        |


## 2. Solution Structure

```text
SmartX/
├── SmartX.Api/
│   ├── Data/
│   ├── Endpoints/
│   └── Services/
├── SmartX.Client/
│   ├── Pages/
│   ├── Layout/
│   ├── Services/
│   └── wwwroot/
├── SmartX.Shared/
│   ├── Models/
│   ├── Trees/
│   └── Graphs/
├── README.md
└── FEEDBACK_UPDATES.md
```

The solution is separated into three projects to improve maintainability and code reuse.

**SmartX.Api** handles telemetry processing, data access, authentication-protected endpoints and mesh network services.

**SmartX.Client** provides the web interface, including the three main application modules.

**SmartX.Shared** contains shared data models and reusable algorithm implementations.


## 3. Prerequisites

Install the following before running the project:

- .NET 10 SDK.
- A compatible IDE, preferably Visual Studio 2026 with the appropriate .NET and ASP.NET workloads.
- Git.
- A browser supporting Blazor WebAssembly.
- Firebase configuration for authentication.

SQLite is used as the database provider, so a separate SQL Server installation is not required.


## 4. Restore and Build

Open a terminal in the repository directory.

Restore dependencies:

```bash
dotnet restore
```

Compile the solution:

```bash
dotnet build
```

If necessary, restore dependencies for individual projects using their `.csproj` files.


## 5. Run the Backend API

Navigate to the API project:

```bash
cd SmartX.Api
dotnet run
```

The backend starts an ASP.NET Core API server.

The development API address used during implementation was:

`http://127.0.0.1:5145`

The port may differ depending on the launch profile.

Ensure Firebase settings required by the API are configured correctly. Do not commit sensitive credentials or authentication tokens to the repository.


## 6. Run the Blazor Frontend

Open another terminal in the repository root:

```bash
dotnet run --project SmartX.Client
```

The frontend development address used during testing was:

`http://127.0.0.1:5282`

Open the displayed frontend URL in your browser and sign in.

The frontend must be configured to communicate with the running SmartX API.


## 7. Database and Telemetry History

Smart-X uses SQLite with Entity Framework Core for application data.

If database migrations need to be applied, navigate to the API project and run:

```bash
dotnet ef database update
```

This assumes the EF Core command-line tools and required project configuration are available.

Historical telemetry used by the AVL index is also saved as JSON Lines data in the API's `App_Data/telemetry-history.jsonl` file.

The historical indexing service reloads these records when the backend starts and inserts them into the AVL tree.

Generated telemetry data should not be committed to GitHub.


## 8. Application Modules

### 8.1 Sensor Data Ingestion and Telemetry

This module allows users to register sensors, ingest telemetry readings and monitor sensor information.

It uses the existing queue-based telemetry processing architecture.

### 8.2 Real-Time Command Stream and History

This module supports device searches, command execution, undo functionality, command history and automated suggestions.

Stacks support undo operations, queues support prioritised telemetry processing, dictionaries support device lookup and sets support uniqueness.

The predictive engine records relationships between sensor alerts and subsequent user actions, allowing suggestions to be ranked using historical frequencies.

### 8.3 Network Topology and Mesh Routing

The final module displays the simulated ESP32 mesh network.

Users can inspect connected sensors, calculate routes to the gateway, simulate device failures, view a minimum spanning tree and retrieve timestamp-filtered historical telemetry.

Network link costs are simulated rather than measured from physical ESP32 wireless hardware.


## 9. AVL Tree — Historical Telemetry

**Implementation:** `SmartX.Shared/Trees/AvlTelemetryTree.cs`

An AVL tree is a self-balancing binary search tree that maintains a height difference of at most one between subtrees.

Smart-X uses timestamps as search keys. Records sharing a timestamp are stored together rather than overwritten.

The tree supports insertion and efficient date-range retrieval.

Example:

```csharp
var tree = new AvlTelemetryTree();

tree.Add(record);

var results = tree.Query(
    fromUtc,
    toUtc);
```

**Performance:**

- Insertion: O(log n).
- Timestamp range search: O(log n + k), where k is the number of returned readings.
- Tree space complexity: O(n).

AVL balancing is especially useful for telemetry, because incoming timestamps are often chronological. An ordinary unbalanced BST could become skewed under sequential insertion.

A separate AVL tree is maintained for each sensor, allowing queries to search the relevant device's history.


## 10. Weighted Graph — Mesh Network Modelling

**Implementation:** `SmartX.Shared/Graphs/MeshGraph.cs`

A weighted undirected graph represents the IoT mesh network.

Vertices represent registered sensors and the central gateway. Edges represent possible wireless connections, while weights represent simulated transmission costs.

The graph is stored using an adjacency-list structure.

Example:

```csharp
var graph = new MeshGraph();

graph.AddNode(
    new MeshVertex(0, "Gateway", "GATEWAY", true, true));

graph.AddNode(
    new MeshVertex(1, "Sensor 1", "AA:BB:CC:DD:EE:01", true));

graph.AddEdge(0, 1, 1.0);
```

Adjacency lists avoid storing a full matrix of connections, making them useful for sparse networks.


## 11. Breadth-First Search — Connectivity

BFS explores graph vertices level by level using a queue and a visited set.

It identifies which sensors remain reachable from the gateway.

Example:

```csharp
var connected = graph.Bfs(0);
```

BFS has time complexity O(V + E), where V represents vertices and E represents edges.

Offline devices are excluded from traversal.


## 12. Prim's Algorithm — Minimum Spanning Tree

Prim's algorithm calculates a minimum spanning tree for the gateway-connected portion of the weighted network.

It selects low-cost links while avoiding cycles.

Example:

```csharp
var mst = graph.Prim(0);
```

The implementation uses a priority queue to select candidate edges efficiently.

Its approximate complexity is O(E log E).

The MST minimises the total weight of selected links. It does not necessarily provide the shortest route from every individual sensor to the gateway.

If the network becomes disconnected, the calculated tree only covers vertices reachable from the chosen gateway.


## 13. Dijkstra's Algorithm — Sensor-to-Gateway Routing

Dijkstra's algorithm identifies a minimum-cost route from a selected sensor to the gateway using positive link weights.

Example:

```csharp
var route = graph.Dijkstra(
    start: 1,
    target: 0);
```

When an intermediate sensor becomes unavailable, the graph excludes that offline vertex and recalculates the route.

If an alternative connection exists, the algorithm may return a different route. Otherwise, it reports the destination as unreachable.

The algorithm uses a priority queue and predecessor tracking to reconstruct the resulting path.


## 14. Network Topology API

The backend exposes authenticated endpoints such as:

| Method | Endpoint                                | Purpose                             |
|--------|-----------------------------------------|-------------------------------------|
| GET    | `/api/network/topology`                 | Retrieve graph, BFS and MST results |
| GET    | `/api/network/route/{sensorId}`         | Calculate a sensor's route          |
| GET    | `/api/network/connected`                | Retrieve gateway-connected devices  |
| PUT    | `/api/network/sensor/{sensorId}/status` | Simulate sensor availability        |
| PUT    | `/api/network/link`                     | Update a simulated link weight      |
| GET    | `/api/telemetry/{sensorDeviceId}/range` | Retrieve AVL-filtered telemetry     |

These endpoints require valid authentication.


## 15. How to Use Network Topology

Sign in to the frontend and open **Network Topology & Mesh Routing** from the homepage or sidebar.

The dashboard displays registered sensors, gateway connectivity, MST weight and network status.

Select a sensor by identifier or MAC address and use **Find Gateway Route** to display its route.

Use **Display Minimum Spanning Tree** to view the calculated low-cost connection structure.

The sensor status control allows users to simulate an offline sensor and observe changes in connectivity.

Historical telemetry can be retrieved by selecting a sensor and specifying UTC start and end timestamps.


## 16. Verification and Testing

The following tests are relevant to the final application:

| Test                | Expected outcome                               |
|---------------------|------------------------------------------------|
| Telemetry ingestion | Reading accepted and processed                 |
| Persistent history  | Records remain after API restart               |
| AVL range query     | Only timestamps inside selected range returned |
| Invalid range       | Bad request returned                           |
| BFS connectivity    | Only reachable online nodes included           |
| Prim's MST          | Low-cost, cycle-free connected structure       |
| Dijkstra routing    | Correct minimum-cost path                      |
| Offline sensor      | Routes recalculate without failed node         |
| Sensor restoration  | Connectivity can be restored                   |
| Main menu           | All three modules open successfully            |

Successful authenticated API responses and telemetry persistence were checked during development. 


## 17. Security and Limitations

Smart-X uses Firebase authentication for protected application functionality.

The final mesh network is a simulation. It does not measure live ESP32 radio signal strengths, physical network power consumption or real packet delivery.

The simulated sensor statuses and link overrides are stored in application memory, so they may reset when the backend restarts.

The AVL telemetry index loads persisted JSONL records into memory. Future versions could use a distributed database for larger deployments.


## 18. Version Control

GitHub is used to track development across the portfolio phases.

Commits document algorithm implementations, API integration, frontend development, styling improvements, testing and documentation.

Lecturer feedback and corresponding improvements are recorded in `FEEDBACK_UPDATES.md`.


## 19. Future Improvements

Possible improvements include cloud-based telemetry ingestion, distributed storage, CI/CD pipelines, automated testing, container deployment, real-time device monitoring and AI-assisted telemetry summaries.

These technologies could improve scalability, reliability, maintainability and operational visibility.
