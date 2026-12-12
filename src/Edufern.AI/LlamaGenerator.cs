using System.Runtime.CompilerServices;
using System.Text;
using Edufern.Core;
using LLama;
using LLama.Common;
using LLama.Sampling;

namespace Edufern.AI;

// Runs a GGUF model on this computer's processor with llama.cpp. No internet is used.
public sealed class LlamaGenerator(string modelsFolder) : ITextGenerator, IDisposable
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private LLamaWeights? _weights;
    private ModelParams? _parameters;

    public bool IsReady => _weights is not null;
    public string Status { get; private set; } = "Search works now. Load the helper for written answers.";

    public async Task LoadAsync(CancellationToken token = default)
    {
        await _lock.WaitAsync(token);
        try
        {
            if (_weights is not null) return;
            var path = Directory.Exists(modelsFolder)
                ? Directory.EnumerateFiles(modelsFolder, "*.gguf").Order().FirstOrDefault() : null;
            if (path is null)
            {
                Status = $"No model found. Copy a .gguf file into {Path.GetFullPath(modelsFolder)}";
                return;
            }
            _parameters = new ModelParams(path) { ContextSize = 2048, GpuLayerCount = 0 };
            _weights = await LLamaWeights.LoadFromFileAsync(_parameters, token);
            Status = $"Ready: {Path.GetFileName(path)}. Answers are made on this computer.";
        }
        catch (Exception error)
        {
            Status = $"Could not load the model. Book search still works. ({error.Message})";
        }
        finally { _lock.Release(); }
    }

    public async IAsyncEnumerable<string> GenerateAsync(string prompt,
        [EnumeratorCancellation] CancellationToken token = default)
    {
        await _lock.WaitAsync(token);
        try
        {
            // Use the chat format stored inside the model file.
            var template = new LLamaTemplate(_weights!.NativeHandle) { AddAssistant = true };
            template.Add("user", prompt);
            var formatted = Encoding.UTF8.GetString(template.Apply());

            var executor = new StatelessExecutor(_weights, _parameters!);
            var settings = new InferenceParams
            {
                MaxTokens = 180,
                AntiPrompts = ["<|im_end|>", "<end_of_turn>"],
                SamplingPipeline = new DefaultSamplingPipeline { Temperature = 0.2f }
            };
            await foreach (var piece in executor.InferAsync(formatted, settings, token))
                yield return piece.Replace("<|im_end|>", "").Replace("<end_of_turn>", "");
        }
        finally { _lock.Release(); }
    }

    public void Dispose() => _weights?.Dispose();
}
