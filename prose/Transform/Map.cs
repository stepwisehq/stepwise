
namespace StepWise.Prose.Transform;

public interface Mappable {
    public int Map(int pos, int? assoc = null);
    public MapResult mapResult(int pos, int? assoc = null);
}

file static class MapUtil {
    public const int lower16 = 0xffff;
    public static double factor16 = Math.Pow(2, 16);

    public static double MakeRecover(int index, int offset) => index + offset * factor16;
    public static double RecoverIndex(int value) => value & lower16;
    public static double RecoverOffset(int value) => (value - (value & lower16)) / factor16;
}

public class MapResult {
    const int DEL_BEFORE = 1;
    const int DEL_AFTER = 2;
    const int DEL_ACROSS = 4;
    const int DEL_SIDE = 8;

    public int Pos { get; init; }
    public int DelInfo { get; init; }
    public double? Recover { get; init; }

    public MapResult(int pos, int delInfo, double? recover) {
        Pos = pos;
        DelInfo = delInfo;
        Recover = recover;
    }

    public bool Deleted => (DelInfo & DEL_SIDE) > 0;
    public bool DeletedBefore => (DelInfo & (DEL_BEFORE | DEL_ACROSS)) > 0;
    public bool DeletedAfter => (DelInfo & (DEL_AFTER | DEL_ACROSS)) > 0;
    public bool DeletedAcross => (DelInfo & DEL_ACROSS) > 0;
}