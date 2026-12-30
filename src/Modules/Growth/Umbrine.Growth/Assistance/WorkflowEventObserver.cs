using Gloaming.Agents.Workflows;
using Microsoft.Agents.AI.Workflows;

namespace Umbrine.Growth.Assistance;

internal sealed class WorkflowEventObserver(Action<WorkflowEvent> observe) : IWorkflowEventObserver
{
    public void OnEvent(WorkflowEvent workflowEvent) => observe(workflowEvent);
}
