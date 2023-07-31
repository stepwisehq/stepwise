using Microsoft.EntityFrameworkCore.Diagnostics;

namespace StepWise.Data.Models.Interceptors;

// public interface IHasInit {
//     public void Init();
// }

// public class InitInterceptor : IMaterializationInterceptor
// {
//     public object InitializedInstance(MaterializationInterceptionData materializationData, object instance)
//     {
//         if (instance is IHasInit hasInit) {
//             Console.WriteLine(hasInit.Dump());
//             hasInit.Init();
//         }

//         return instance;
//     }
// }