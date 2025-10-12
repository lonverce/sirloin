using System;
using System.Threading;
using System.Threading.Tasks;
using Sirloin.Loreals;

namespace Sirloin.WorkSchedules.Steps;

public abstract class StepState(LorealImportRequest options, LorealClient client)
{
    protected readonly LorealImportRequest Options = options;
    protected readonly LorealClient Client = client;

    public virtual string Name => GetType().Name;

    public abstract Task<StepState> DoNextAsync(CancellationToken token = default);

    public static readonly StepState End = new EndStepState();

    private class EndStepState() : StepState(null!, null!)
    {
        public override Task<StepState> DoNextAsync(CancellationToken token = default)
        {
            return Task.FromResult<StepState>(this);
        }
    }
}