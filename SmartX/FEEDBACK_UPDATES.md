Smart-X PoE — Lecturer Feedback and Improvements

Part 2 Feedback Summary

Original Part 2 mark: 72/100

The lecturer acknowledged the effective deployment of the Smart-X web interface, priority queues, undo stack, dictionaries, and sets. 
Suggestions for enhancements were made regarding the predictive suggestion engine, application navigation, and the redundant storage of device states.


1. Predictive Action and Suggestion Engine

Feedback: The initial prediction service depended on static thresholds and lacked the capability to learn which commands corresponded to particular sensor alerts.

Improvement implemented: The prediction feature has been enhanced to track connections between sensor alerts, operator commands, and device searches. 
                         Past alert-action patterns are saved using Entity Framework Core and SQLite. 
                         The prediction service now utilises recorded occurrence frequencies to produce informed suggestions.

Verification: Tests for database migration and ranking of repeated actions were carried out successfully.


2. Main Menu Navigation

Feedback: The Network Topology module appeared as unavailable, and moving between pages sometimes caused the application state to reset.

Improvement implemented: The Network Topology dashboard has been enabled and incorporated into the current Smart-X homepage and sidebar. 
                         Now, all three main modules can be reached via the application's navigation.

Verification: Testing of the new dashboard route and homepage integration took place during Part 3 development. 
              Additional testing to ensure state persistence across pages is still planned for the final verification phase.


3. Network Topology and Mesh Routing

Prior status: The module was allocated for the final PoE.

Improvement implemented: Introduced an AVL-based historical telemetry index, a weighted mesh graph, BFS traversal, Prim's minimum spanning tree, and Dijkstra routing. 
                         Developed API endpoints alongside a Blazor dashboard to enable network visualisation, sensor routing, and simulated sensor failure scenarios.

Validation: The authenticated API endpoints underwent testing throughout development.
            Complete demonstrations of multi-sensor failure and rerouting are still pending.


4. Interface Consistency

Improvement implemented: Refined the Network Topology page and revamped the Command Stream styling to match the current Smart-X visual theme,
                         incorporating navigation elements, typography, burgundy and pink gradients, rounded cards, and responsive layouts.


5. Collections and Device-State Management

Feedback: Certain device-state details appeared multiple times in different dictionaries.

Current status: The current dictionary, queue, stack, and set features have been preserved as the Part 3 algorithms were incorporated.               


Conclusion

The concluding PoE builds upon Parts 1 and 2 by incorporating feedback from the lecturer, 
expanding telemetry history management, introducing graph-based routing, and integrating the final Network Topology module into the current Smart-X web application.
