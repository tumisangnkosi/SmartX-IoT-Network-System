using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using SmartX.Shared.Dto;
using SmartX.Shared.Models;
using SmartX.Shared.Validation;
using SmartX.Shared.Graphs;

namespace SmartX.Client.Services;

/// <summary>
/// Single typed client wrapping all HTTP calls to the Smart-X API.
/// Every method is async — the client never blocks the UI thread
/// while waiting on a network call.
/// </summary>
public class SmartXApiClient
{
    private readonly HttpClient _http;

    // Must mirror the API's ConfigureHttpJsonOptions (Program.cs) —
    // both sides serialize enums as strings, not numbers.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public SmartXApiClient(HttpClient http)
    {
        _http = http;
            
    }

    public async Task<List<AlertDto>> GetAlertsAsync()
    {
        var result = await _http.GetFromJsonAsync<List<AlertDto>>("api/alerts", JsonOptions);
        return result ?? new List<AlertDto>();
    }

    public async Task<List<SensorDevice>> GetSensorsAsync()
    {
        var result = await _http.GetFromJsonAsync<List<SensorDevice>>("api/sensors", JsonOptions);
        return result ?? new List<SensorDevice>();
    }

    public async Task<SensorDevice?> GetSensorAsync(int id)
    {
        return await _http.GetFromJsonAsync<SensorDevice>($"api/sensors/{id}", JsonOptions);
    }

    public async Task<(bool Success, string? Error)> RegisterSensorAsync(SensorRegistrationDto dto)
    {
        var response = await _http.PostAsJsonAsync("api/sensors", dto, JsonOptions);

        if (response.IsSuccessStatusCode)
        {
            return (true, null);
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        return (false, errorBody);
    }

    public async Task<(bool Success, TelemetryReadingRecord? Record, string? Error)> IngestReadingAsync(TelemetryReadingDto dto)
    {
        var response = await _http.PostAsJsonAsync("api/telemetry/ingest", dto, JsonOptions);

        if (response.IsSuccessStatusCode)
        {
            var record = await response.Content.ReadFromJsonAsync<TelemetryReadingRecord>(JsonOptions);
            return (true, record, null);
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        return (false, null, errorBody);
    }

    public async Task<List<TelemetryReadingRecord>> GetHistoryAsync(int sensorDeviceId)
    {
        var result = await _http.GetFromJsonAsync<List<TelemetryReadingRecord>>($"api/telemetry/{sensorDeviceId}/history", JsonOptions);
        return result ?? new List<TelemetryReadingRecord>();
    }

    // Get the chronological telemetry timeline from SortedDictionary.
    public async Task<List<TelemetryReadingRecord>> GetSensorTimelineAsync(
        int sensorDeviceId)
    {
        var result =
            await _http.GetFromJsonAsync<List<TelemetryReadingRecord>>(
                $"api/telemetry/{sensorDeviceId}/timeline",
                JsonOptions);

        return result ?? new List<TelemetryReadingRecord>();
    }


    public async Task<AggregateResultDto?> AggregateAsync(AggregateRequestDto dto)
    {
        var response = await _http.PostAsJsonAsync("api/telemetry/aggregate", dto, JsonOptions);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<AggregateResultDto>(JsonOptions)
            : null;
    }
    
    public async Task<(bool Success, string? Error)> UploadMediaAsync(int sensorDeviceId, string fileName, string contentType, Stream fileStream)
    {
        using var content = new MultipartFormDataContent();
        using var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);

        content.Add(streamContent, "file", fileName);
        content.Add(new StringContent(sensorDeviceId.ToString()), "sensorDeviceId");

        var response = await _http.PostAsync("api/media/upload", content);

        if (response.IsSuccessStatusCode)
            return (true, null);

        var error = await response.Content.ReadAsStringAsync();
        return (false, error);
    }

    public async Task<List<MediaAttachment>> GetAttachmentsAsync(int sensorDeviceId)
    {
        var result = await _http.GetFromJsonAsync<List<MediaAttachment>>($"api/media/sensor/{sensorDeviceId}", JsonOptions);
        return result ?? new List<MediaAttachment>();
    }

    public async Task<byte[]> DownloadAttachmentAsync(int attachmentId)
    {
        using var response = await _http.GetAsync(
            $"api/media/{attachmentId}/download");

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsByteArrayAsync();
    }


    public async Task<List<DeploymentNode>> GetDeploymentNodesAsync()
    {
        var result = await _http.GetFromJsonAsync<List<DeploymentNode>>("api/deployment/nodes", JsonOptions);
        return result ?? new List<DeploymentNode>();
    }

    public async Task<(bool Success, string? Error)> CreateDeploymentNodeAsync(DeploymentNode node)
    {
        var response = await _http.PostAsJsonAsync("api/deployment/nodes", node, JsonOptions);

        if (response.IsSuccessStatusCode)
            return (true, null);

        var error = await response.Content.ReadAsStringAsync();
        return (false, error);
    }

    public async Task<ValidationResult?> ValidateDeploymentNodeAsync(int nodeId)
    {
        return await _http.GetFromJsonAsync<ValidationResult>($"api/deployment/validate/{nodeId}", JsonOptions);
    }


    // Send a manual override command to a registered device.
    public async Task<(bool Success, string? Error)> IssueCommandAsync(
        int sensorDeviceId,
        string commandType,
        string newState,
        Guid alertCorrelationId)
    {
        var request = new
        {
            SensorDeviceId = sensorDeviceId,
            CommandType = commandType,
            NewState = newState,
            AlertCorrelationId = alertCorrelationId
        };

        using var response = await _http.PostAsJsonAsync(
            "api/commands", request, JsonOptions);

        if (response.IsSuccessStatusCode)
            return (true, null);

        var error = await response.Content.ReadAsStringAsync();
        return (false, error);
    }


    // Undo the most recently issued command.
    public async Task<(bool Success, string? Error)> UndoLastCommandAsync()
    {
        using var response = await _http.PostAsync(
            "api/commands/undo", null);

        if (response.IsSuccessStatusCode)
            return (true, null);

        var error = await response.Content.ReadAsStringAsync();
        return (false, error);
    }

    // Retrieve command history, newest first.
    public async Task<List<DeviceCommand>> GetCommandHistoryAsync()
    {
        var result = await _http.GetFromJsonAsync<List<DeviceCommand>>(
            "api/commands/history", JsonOptions);

        return result ?? new List<DeviceCommand>();
    }

    // Record an operator's completed device search.
    public async Task<bool> RecordDeviceSearchAsync(
        string searchTerm,
        Guid alertCorrelationId)
    {
        if (string.IsNullOrWhiteSpace(searchTerm) ||
            alertCorrelationId == Guid.Empty)
        {
            return false;
        }

        var request = new
        {
            SearchTerm = searchTerm.Trim(),
            AlertCorrelationId = alertCorrelationId
        };

        using var response = await _http.PostAsJsonAsync(
            "api/search-history", request, JsonOptions);

        return response.IsSuccessStatusCode;
    }


    // Retrieve recorded device search history.
    public async Task<List<DeviceSearchRecord>> GetDeviceSearchHistoryAsync()
    {
        var result = await _http.GetFromJsonAsync<List<DeviceSearchRecord>>(
            "api/search-history", JsonOptions);

        return result ?? new List<DeviceSearchRecord>();
    }

    // Retrieve recommendations generated from telemetry and operator history.
    public async Task<List<AutomatedInsight>> GetAutomatedInsightsAsync()
    {
        var result = await _http.GetFromJsonAsync<List<AutomatedInsight>>(
            "api/insights", JsonOptions);

        return result ?? new List<AutomatedInsight>();
    }
    public async Task<List<string>> GetQueueProcessingHistoryAsync()
    {
        var result = await _http.GetFromJsonAsync<List<string>>(
            "api/telemetry/queue/history");

        return result ?? new List<string>();
    }
    // Retrieve the controlled priority queue demonstration.
    public async Task<string> GetQueueDemoAsync()
    {
        return await _http.GetStringAsync(
            "api/telemetry/queue/demo");
    }

    public async Task<(DeviceImportResult? Result, string? Error)>
        ImportDevicesAsync(Stream fileStream, string fileName)
    {
        using var content = new MultipartFormDataContent();
        using var streamContent = new StreamContent(fileStream);

        streamContent.Headers.ContentType =
            new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");

        content.Add(streamContent, "file", fileName);

        using var response = await _http.PostAsync(
            "api/device-import", content);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            return (null, error);
        }

        var result = await response.Content
            .ReadFromJsonAsync<DeviceImportResult>(JsonOptions);

        return (result, null);
    }

    public Uri? BaseAddress => _http.BaseAddress;


    // PART 3: NETWORK TOPOLOGY AND MESH ROUTING

    // Retrieve the complete simulated mesh network.
    public async Task<MeshSnapshot?> GetMeshAsync()
    {
        return await _http.GetFromJsonAsync<MeshSnapshot>(
            "api/network/topology",
            JsonOptions);
    }

    // Calculate the best weighted route to the gateway.
    public async Task<MeshRoute?> GetMeshRouteAsync(int sensorId)
    {
        return await _http.GetFromJsonAsync<MeshRoute>(
            $"api/network/route/{sensorId}",
            JsonOptions);
    }

    // Simulate taking a sensor online or offline.
    public async Task<bool> SetMeshNodeOnlineAsync(
        int sensorId,
        bool online)
    {
        using var response = await _http.PutAsJsonAsync(
            $"api/network/sensor/{sensorId}/status",
            new { Online = online });

        return response.IsSuccessStatusCode;
    }

    // Update the cost of a simulated wireless connection.
    public async Task<bool> SetMeshLinkAsync(
        int from,
        int to,
        double weight)
    {
        using var response = await _http.PutAsJsonAsync(
            "api/network/link",
            new
            {
                From = from,
                To = to,
                Weight = weight
            });

        return response.IsSuccessStatusCode;
    }

    // Query historical telemetry from the AVL tree.
    public async Task<TelemetryRangeResponse?>
        GetMeshTelemetryAsync(
            int sensorId,
            DateTime fromUtc,
            DateTime toUtc)
    {
        string from = Uri.EscapeDataString(
            fromUtc.ToUniversalTime().ToString("O"));

        string to = Uri.EscapeDataString(
            toUtc.ToUniversalTime().ToString("O"));

        return await _http.GetFromJsonAsync<TelemetryRangeResponse>(
            $"api/telemetry/{sensorId}/range" +
            $"?fromUtc={from}&toUtc={to}",
            JsonOptions);
    }

}