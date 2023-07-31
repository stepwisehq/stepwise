using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace StepWise.Data.Interceptors;

// public class SelectForUpdateCommandInterceptor : DbCommandInterceptor { // https://learn.microsoft.com/en-us/ef/core/logging-events-diagnostics/interceptors#example-command-interception-to-add-query-hints
//     public override InterceptionResult<object> ScalarExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
//     {
//         ManipulateCommand(command);
//         return result;
//     }

//     public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
//     {
//         ManipulateCommand(command);
//         return new(result);
//     }

//     public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
//     {
//         ManipulateCommand(command);
//         return result;
//     }

//     public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
//     {
//         ManipulateCommand(command);
//         return new(result);
//     }

//     private static void ManipulateCommand(IDbCommand command)
//     {
//         if (command.CommandText.StartsWith("-- ForUpdate", StringComparison.Ordinal)) {
//             command.CommandText += " FOR UPDATE";
//         }

//         if (command.CommandText.StartsWith("-- ForUpdateSkipLocked")) {
//             command.CommandText += " FOR UPDATE SKIP LOCKED";
//         }
//     }
// }

// public static class UpdateTags {
//     public static readonly string ForUpdate = "ForUpdate";
//     public static readonly string ForUpdateSkipLocked = "ForUpdateSkipLocked";
// }