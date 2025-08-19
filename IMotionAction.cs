using System.Threading;
using System.Threading.Tasks;

namespace PI_Control
{
    public interface IMotionAction
    {
        /// <summary>
        /// Called after the motor settles at a position.
        /// </summary>
        Task OnArrivedAsync(double x, double y, CancellationToken ct);

        /// <summary>
        /// Called in a sequence after arriving at each step.
        /// </summary>
        Task OnStepAsync(int index, int total, double x, double y, CancellationToken ct);
    }
}
