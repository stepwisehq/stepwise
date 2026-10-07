using Aspire.Hosting.ApplicationModel;

namespace StepWise.AppHost;

public static class AssistantResource {
    public const string Model = "Qwen/Qwen3.5-4B";

    public static IResourceBuilder<ContainerResource> AddAssistantModel(this IDistributedApplicationBuilder builder) =>
        builder.AddContainer("assistant-model", "vllm/vllm-openai", "v0.31.0")
            .WithContainerRuntimeArgs("--device", "nvidia.com/gpu=all", "--shm-size", "2g")
            .WithVolume("stepwise-assistant-models", "/root/.cache/huggingface")
            .WithHttpEndpoint(targetPort: 8000, name: "http")
            .WithHttpHealthCheck("/health")
            .WithArgs(
                "--model", Model,
                "--revision", "851bf6e806efd8d0a36b00ddf55e13ccb7b8cd0a",
                "--host", "0.0.0.0",
                "--port", "8000",
                "--language-model-only",
                "--max-model-len", "16384",
                "--max-num-seqs", "2",
                "--gpu-memory-utilization", "0.75",
                "--enable-auto-tool-choice",
                "--tool-call-parser", "qwen3_coder",
                "--reasoning-parser", "qwen3",
                "--default-chat-template-kwargs", "{\"enable_thinking\":false}");
}
