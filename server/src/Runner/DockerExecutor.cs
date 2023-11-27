using Docker.DotNet;
using Docker.DotNet.Models;
using StepWise.Services;

public class DockerExecutor {


    public async Task<string> Execute() {
        List<string> output = [];

        using var containerLogsCts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var _cts = new CancellationTokenSource();
            var _dockerClient = new DockerClientConfiguration().CreateClient();
            var _imageId = "sw-runner";

            var createContainerResponse = await _dockerClient.Containers.CreateContainerAsync(
                new CreateContainerParameters()
                {
                    Image = _imageId,
                    Name = Guid.NewGuid().ToString(),
                    Tty = false,
                    HostConfig = new() {
                        NetworkMode = "host"
                    }
                },
                _cts.Token
            );

            await _dockerClient.Containers.StartContainerAsync(
                createContainerResponse.ID,
                new ContainerStartParameters(),
                _cts.Token
            );

            containerLogsCts.CancelAfter(TimeSpan.FromSeconds(5));

            var logStream = await _dockerClient.Containers.GetContainerLogsAsync(
                createContainerResponse.ID,
                false,
                new ContainerLogsParameters
                {
                    ShowStderr = true,
                    ShowStdout = true,
                    Timestamps = false,
                    Follow = true
                },
                containerLogsCts.Token
            );

            await _dockerClient.Containers.StopContainerAsync(
                createContainerResponse.ID,
                new ContainerStopParameters(),
                _cts.Token
            );

            var (stdout, stderr) = await logStream.ReadOutputToEndAsync(_cts.Token);
 
            return stdout;
    }
}