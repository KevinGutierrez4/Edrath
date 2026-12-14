using System.Collections;
using Edrath.Persistence;
namespace Edrath.Prologue
{
    // Optional presentation contract; the campaign host retains scene loading and disk writes.
    public interface IPrologueArrivalPresentation
    {
        bool Ready { get; }
        bool Completed { get; }
        bool Prepare();
        IEnumerator PlayArrival();
        void StampArrival(SaveData snapshot);
    }
}
