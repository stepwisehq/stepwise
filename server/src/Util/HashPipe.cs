using System.Buffers;
using System.IO.Pipelines;
using System.Security.Cryptography;


namespace StepWise.IO;

public class HashPipeReader : PipeReader {
    private readonly PipeReader _reader;
    private readonly IncrementalHash _hasher;
    private ReadOnlySequence<byte>? _mem = null;

    public HashPipeReader(PipeReader reader, HashAlgorithmName algo) {
        _reader = reader;
        _hasher = IncrementalHash.CreateHash(algo);
    }

    public override void AdvanceTo(SequencePosition consumed, SequencePosition examined) {
        if (_mem != null)
            _hasher.AppendData(_mem.Value.Slice(0, (int)_mem.Value.GetOffset(examined)).ToArray());

        _mem = null;
        _reader.AdvanceTo(consumed, examined);
    }

    public override async ValueTask<ReadResult> ReadAsync(CancellationToken cancellationToken = default) {
        var result = await _reader.ReadAsync(cancellationToken);
        _mem = result.Buffer;
        return result;
    }

    public override bool TryRead(out ReadResult result) {
        var success = _reader.TryRead(out result);
        if (success) _hasher.AppendData(result.Buffer.ToArray());
        return success;
    }

    public override void AdvanceTo(SequencePosition consumed) => _reader.AdvanceTo(consumed);

    public override void CancelPendingRead() => _reader.CancelPendingRead();

    public override void Complete(Exception? exception = null) => _reader.Complete(exception);
}

public class HashPipeWriter : PipeWriter {
    private readonly PipeWriter _writer;
    private readonly IncrementalHash _hasher;
    private Memory<byte>? _mem = null;

    public HashPipeWriter(PipeWriter writer, HashAlgorithmName algo) {
        _writer = writer;
        _hasher = IncrementalHash.CreateHash(algo);
    }

    public byte[] GetHash() => _hasher.GetCurrentHash();

    public override void Advance(int bytes) {
        if (_mem != null)
            _hasher.AppendData(_mem.Value[..bytes].ToArray());

        _mem = null;
        _writer.Advance(bytes);
    }

    public override async ValueTask<FlushResult> WriteAsync(
        ReadOnlyMemory<byte> source, CancellationToken cancellationToken = default)
    {
        var result = await _writer.WriteAsync(source, cancellationToken);
        _hasher.AppendData(source.ToArray());
        return result;
    }

    public override void CancelPendingFlush() => _writer.CancelPendingFlush();

    public override void Complete(Exception? exception = null) => _writer.Complete(exception);

    public override async ValueTask<FlushResult> FlushAsync(CancellationToken cancellationToken = default) =>
        await _writer.FlushAsync(cancellationToken);

    public override Memory<byte> GetMemory(int sizeHint = 0) {
        _mem = _writer.GetMemory(sizeHint);
        return _mem.Value;
    }

    public override Span<byte> GetSpan(int sizeHint = 0) =>
        throw new NotImplementedException("GetSpan is not implemented for HashPipeWriter");
}