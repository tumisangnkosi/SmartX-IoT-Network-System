using Microsoft.EntityFrameworkCore;
using SmartX.Api.Data;
using SmartX.Shared.Models;
using SmartX.Shared.Validation;

namespace SmartX.Api.Endpoints;

public static class DeploymentEndpoints
{
    public static void MapDeploymentEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/deployment").WithTags("Deployment").RequireAuthorization(); 

        // POST /api/deployment/nodes — create a node (e.g. "Facility A", or "Zone 1" with a ParentId)
        group.MapPost("/nodes", async (DeploymentNode node, SmartXDbContext db) =>
        {
            db.DeploymentNodes.Add(node);
            await db.SaveChangesAsync();
            return Results.Created($"/api/deployment/nodes/{node.Id}", node);
        });

        // GET /api/deployment/nodes — list all nodes (flat), useful for building a picker in the UI
        group.MapGet("/nodes", async (SmartXDbContext db) =>
        {
            var nodes = await db.DeploymentNodes.OrderBy(n => n.Id).ToListAsync();
            return Results.Ok(nodes);
        });

        // GET /api/deployment/validate/{nodeId} — recursively validates the node's hierarchy chain
        group.MapGet("/validate/{nodeId:int}", async (int nodeId, SmartXDbContext db) =>
        {
            var allNodes = await db.DeploymentNodes.ToListAsync();
            var validator = new DeploymentTreeValidator(allNodes);
            var result = validator.Validate(nodeId);
            return Results.Ok(result);
        });
    }
}