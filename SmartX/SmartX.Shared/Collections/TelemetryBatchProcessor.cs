using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Shared.Collections;

/// <summary>
/// Manages raw telemetry as sequential jagged-array batches (simulating
/// polling cycles where each cycle may capture a different number of
/// readings), then transfers/flattens that raw data into an optimised
/// List&lt;float&gt; for downstream processing.
///
/// Jagged array chosen over a rectangular multi-dimensional array
/// (float[,]) because batch sizes are not guaranteed to be uniform —
/// a real gateway won't receive exactly the same reading count every cycle.
/// </summary>
public class TelemetryBatchProcessor
{
    // Jagged array: each element is an independent float[] batch.
    private float[][] _rawBatches;

    public TelemetryBatchProcessor(int batchCount)
    {
        _rawBatches = new float[batchCount][];
    }

    /// <summary>
    /// Stores one raw batch (e.g. one polling cycle's readings) at the given index.
    /// </summary>
    public void SetBatch(int batchIndex, float[] readings)
    {
        if (batchIndex < 0 || batchIndex >= _rawBatches.Length)
            throw new ArgumentOutOfRangeException(nameof(batchIndex));

        _rawBatches[batchIndex] = readings;
    }

    /// <summary>
    /// Flattens all raw jagged-array batches into a single, optimised
    /// List&lt;float&gt; — the transfer from raw storage into the
    /// Collections layer that the rest of the pipeline works with.
    /// </summary>
    public List<float> TransferToList()
    {
        var result = new List<float>();

        foreach (var batch in _rawBatches)
        {
            if (batch is null) continue; // batch slot not yet populated

            foreach (var reading in batch)
            {
                result.Add(reading);
            }
        }

        return result;
    }
}