using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace PI_Control
{
    public class MotionActions : IMotionAction
    {
        public async Task OnArrivedAsync(double x, double y, CancellationToken ct)
        {
            // Example: toggle IO output
            Debug.WriteLine($"[Custom] Arrived at ({x},{y})");
            await Task.Delay(200, ct); // simulate trigger
        }

        public async Task OnStepAsync(int index, int total, double x, double y, CancellationToken ct)
        {
            // Example: log or sensor wait
            Debug.WriteLine($"[Custom] Step {index + 1}/{total} at ({x},{y})");
            // Example: wait for a sensor bit (replace with your real check)
            await Task.Delay(500, ct);
        }
    }
}
