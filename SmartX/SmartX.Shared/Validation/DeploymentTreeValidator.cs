using System;
using SmartX.Shared.Models;


namespace SmartX.Shared.Validation;

/// <summary>
/// Recursively validates that a deployment node is safely anchored
/// within the facility hierarchy (e.g. Sub-Zone B -> Zone 1 -> Facility A)
/// by walking the ParentId chain upward until a root node is reached.
/// </summary>
public class DeploymentTreeValidator
{
    // Defensive depth guard — prevents stack overflow from circular
    // or corrupted parent references in simulated/malformed data.
    private const int MaxDepth = 50;

    private readonly Dictionary<int, DeploymentNode> _nodesById;

    public DeploymentTreeValidator(IEnumerable<DeploymentNode> allNodes)
    {
        _nodesById = allNodes.ToDictionary(n => n.Id);
    }

    /// <summary>
    /// Entry point: validates the node identified by nodeId.
    /// </summary>
    public ValidationResult Validate(int nodeId)
    {
        if (!_nodesById.ContainsKey(nodeId))
            return ValidationResult.Fail($"Node {nodeId} does not exist in the deployment tree.");

        return ValidateRecursive(nodeId, depth: 0, path: new List<string>());
    }

    private ValidationResult ValidateRecursive(int nodeId, int depth, List<string> path)
    {
        // --- Base case 1: depth guard against circular/corrupt references ---
        if (depth >= MaxDepth)
        {
            return ValidationResult.Fail(
                $"Exceeded maximum hierarchy depth ({MaxDepth}). " +
                "Likely a circular parent reference — path: " + string.Join(" -> ", path));
        }

        // Should not happen given the existence check in Validate(),
        // but a defensive guard for recursive calls on bad ParentId values.
        if (!_nodesById.TryGetValue(nodeId, out var node))
        {
            return ValidationResult.Fail(
                $"Broken reference: node {nodeId} does not exist. Path so far: " +
                string.Join(" -> ", path));
        }

        path.Add(node.Name);

        // --- Base case 2: reached the root of the hierarchy — success ---
        if (node.ParentId is null)
        {
            return ValidationResult.Success(string.Join(" -> ", path));
        }

        // --- Recursive case: climb one level up the tree ---
        return ValidateRecursive(node.ParentId.Value, depth + 1, path);
    }
}

/// <summary>
/// Result of a recursive validation pass, including the resolved
/// hierarchy path for display in the UI.
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; init; }
    public string Message { get; init; } = string.Empty;

    public static ValidationResult Success(string path) =>
        new() { IsValid = true, Message = $"Valid hierarchy: {path}" };

    public static ValidationResult Fail(string reason) =>
        new() { IsValid = false, Message = reason };
}
