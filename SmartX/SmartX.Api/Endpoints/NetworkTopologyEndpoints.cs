using Microsoft.EntityFrameworkCore;
using SmartX.Api.Data;
using SmartX.Api.Services;

namespace SmartX.Api.Endpoints;

public static class NetworkTopologyEndpoints
{
    public static void MapNetworkTopologyEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/network")
            .WithTags("Network Topology")
            .RequireAuthorization();

        // GET: /api/network/topology
        // Returns all nodes, edges, reachable devices
        // and the minimum spanning tree.
        group.MapGet("/topology", async (
            SmartXDbContext db,
            MeshNetworkService mesh) =>
        {
            var sensors = await db.SensorDevices
                .AsNoTracking()
                .ToListAsync();

            var topology = mesh.GetSnapshot(sensors);

            return Results.Ok(topology);
        });

        // GET: /api/network/route/1
        // Calculates the shortest weighted route
        // from a sensor to the central gateway.
        group.MapGet("/route/{sensorId:int}", async (
            int sensorId,
            SmartXDbContext db,
            MeshNetworkService mesh) =>
        {
            var sensors = await db.SensorDevices
                .AsNoTracking()
                .ToListAsync();

            if (!sensors.Any(s => s.Id == sensorId))
            {
                return Results.NotFound(
                    "Sensor not found.");
            }

            var route = mesh.GetRoute(
                sensors, sensorId);

            return Results.Ok(route);
        });

        // GET: /api/network/connected
        // Uses BFS results to identify the devices
        // currently connected to the gateway.
        group.MapGet("/connected", async (
            SmartXDbContext db,
            MeshNetworkService mesh) =>
        {
            var sensors = await db.SensorDevices
                .AsNoTracking()
                .ToListAsync();

            var topology = mesh.GetSnapshot(sensors);

            return Results.Ok(new
            {
                GatewayId = 0,
                ConnectedSensorIds =
                    topology.ReachableIds
                        .Where(id => id != 0)
                        .ToList(),
                TotalConnected =
                    topology.ReachableIds
                        .Count(id => id != 0),
                AllOnlineNodesConnected =
                    topology.AllOnlineNodesConnected
            });
        });

        // PUT: /api/network/sensor/1/status
        // Simulates a sensor going online or offline.
        group.MapPut("/sensor/{sensorId:int}/status",
            async (
                int sensorId,
                SensorStatusRequest request,
                SmartXDbContext db,
                MeshNetworkService mesh) =>
            {
                bool exists = await db.SensorDevices
                    .AnyAsync(s => s.Id == sensorId);

                if (!exists)
                {
                    return Results.NotFound(
                        "Sensor not found.");
                }

                mesh.SetOnline(sensorId, request.Online);

                return Results.Ok(new
                {
                    SensorId = sensorId,
                    Online = request.Online,
                    Message = request.Online
                        ? "Sensor restored successfully."
                        : "Sensor marked offline."
                });
            });

        // PUT: /api/network/link
        // Updates a simulated wireless-link cost.
        group.MapPut("/link", async (
            MeshLinkRequest request,
            SmartXDbContext db,
            MeshNetworkService mesh) =>
        {
            var sensors = await db.SensorDevices
                .AsNoTracking()
                .ToListAsync();

            bool updated = mesh.SetLink(
                request.From,
                request.To,
                request.Weight,
                sensors);

            if (!updated)
            {
                return Results.BadRequest(
                    "Invalid sensors or link weight.");
            }

            return Results.Ok(new
            {
                Message = "Simulated link updated.",
                request.From,
                request.To,
                request.Weight
            });
        });
    }
}

// DTO used when changing sensor availability.
public sealed record SensorStatusRequest(bool Online);

// DTO used when updating a wireless link.
public sealed record MeshLinkRequest(
    int From,
    int To,
    double Weight);
