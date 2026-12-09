using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace PROmaderas.AccesoADatos
{
    public class EstrategiaReintentosSql : SqlServerRetryingExecutionStrategy
    {
        public EstrategiaReintentosSql(ExecutionStrategyDependencies dependencies)
            : base(dependencies,
                   maxRetryCount: 6,
                   maxRetryDelay: TimeSpan.FromSeconds(15),
                   errorNumbersToAdd: null)
        {
        }

        private bool HayTransaccionManual =>
            Dependencies.CurrentContext.Context.Database.CurrentTransaction != null;

        public override TResult Execute<TState, TResult>(
            TState state,
            Func<DbContext, TState, TResult> operation,
            Func<DbContext, TState, ExecutionResult<TResult>>? verifySucceeded)
        {
            if (HayTransaccionManual)
                return operation(Dependencies.CurrentContext.Context, state);

            return base.Execute(state, operation, verifySucceeded);
        }

        public override Task<TResult> ExecuteAsync<TState, TResult>(
            TState state,
            Func<DbContext, TState, CancellationToken, Task<TResult>> operation,
            Func<DbContext, TState, CancellationToken, Task<ExecutionResult<TResult>>>? verifySucceeded,
            CancellationToken cancellationToken = default)
        {
            if (HayTransaccionManual)
                return operation(Dependencies.CurrentContext.Context, state, cancellationToken);

            return base.ExecuteAsync(state, operation, verifySucceeded, cancellationToken);
        }
    }
}
