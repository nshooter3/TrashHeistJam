using Photon.Deterministic;

namespace Quantum.Devhouse
{
    public abstract class AbstractDevhouseDeterministicCommand : DeterministicCommand
    {
        public abstract void Execute(Frame frame);
    }
}
