using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Shared.Models;

/// <summary>
/// A single node in the deployment hierarchy tree
/// (e.g. Facility A -> Zone 1 -> Sub-Zone B -> Node).
/// The recursive validator walks up via ParentId to confirm
/// a sensor's node is legitimately anchored in the tree.
/// </summary>
public class DeploymentNode
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty; // e.g. "Sub-Zone B"

    public int? ParentId { get; set; }                // null = root (Facility level)

    public List<DeploymentNode> Children { get; set; } = new();
}
