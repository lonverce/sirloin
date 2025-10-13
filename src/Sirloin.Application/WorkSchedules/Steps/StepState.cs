using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace Sirloin.WorkSchedules.Steps;

public abstract class StepState<TContext> : ITransientDependency
    where TContext : class
{
    public virtual string Name => GetType().Name;

    public abstract Task<StepState<TContext>> DoNextAsync(TContext context, CancellationToken token = default);

    public static readonly StepState<TContext> End = new EndStepState();

    private class EndStepState() : StepState<TContext>
    {
        public override Task<StepState<TContext>> DoNextAsync(TContext context, CancellationToken token = default)
        {
            return Task.FromException<StepState<TContext>>(new InvalidOperationException("It's EndStepState"));
        }
    }
}