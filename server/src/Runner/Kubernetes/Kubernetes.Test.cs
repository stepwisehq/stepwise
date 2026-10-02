using Xunit;
using Xunit.Abstractions;
using FluentAssertions;

using StepWise.Executors.Kubernetes;

namespace StepWise.Executors.Kubernetes.Test;

public class KubernetesExecutorTest {
    public ITestOutputHelper Out;

    public KubernetesExecutorTest(ITestOutputHelper @out) {
        Out = @out;
    }

    [Fact(Skip = "Requires a configured local Kubernetes cluster.")] public async void TestListPods() {
        var ex = new KubernetesExecutor();
        var pods = await ex.ListPods();

        Out.WriteLine(pods.Items.Dump());

        Assert.True(false);
    }

    [Fact(Skip = "Requires a configured local Kubernetes cluster and pre-existing job.")] public async void TestCreateJob() {
        var ex = new KubernetesExecutor();
        var pods = await ex.CreateJob();

        Out.WriteLine(pods.Dump());

        Assert.True(false);
    }
}
