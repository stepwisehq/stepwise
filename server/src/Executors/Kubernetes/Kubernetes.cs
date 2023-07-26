using k8s;
using k8s.Models;

namespace StepWise.Executors.Kubernetes;



public class KubernetesExecutor {

    public async Task<V1PodList> ListPods() {
        var config = KubernetesClientConfiguration.BuildConfigFromConfigFile();

        var client = new k8s.Kubernetes(config);

        var pods = await client.ListNamespacedPodAsync("kube-system");
        return pods;
    }

    public async Task<V1Job> CreateJob() {
        var config = KubernetesClientConfiguration.BuildConfigFromConfigFile();
        var client = new k8s.Kubernetes(config);

        var podSpec = new V1PodSpec() {
            RestartPolicy = "Never",
            Containers = new List<V1Container> {
                new() { Name = "runner", Image = "postgres", Args = new List<string> {"ls"} }
            }
        };

        var template = new V1PodTemplateSpec();

        var job = new V1Job() {
            Metadata = new() {
                Name = "foojob"
            },
            Spec = new() {

                Template = new() {
                    Spec = podSpec,
                }
            }
        };

        // await client.CreateNamespacedJobAsync(job, "default");

        // await Task.Delay(4000);

        return await client.ReadNamespacedJobStatusAsync("foojob", "default");
    }
}