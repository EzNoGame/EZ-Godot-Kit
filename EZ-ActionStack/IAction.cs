using System.Threading;
using System.Threading.Tasks;

namespace EZActionStack.ActionStack;

public interface IAction<TContext>
{
    bool MutateState => true;
    Task<ActionOutcome> Execute(TContext ctx, ActionBlock<TContext> block, CancellationToken ct, bool hasMutatedState);
}

public enum ActionOutcome
{
    Success,
    Fizzled,
    Cancelled,
    Failure,
}
