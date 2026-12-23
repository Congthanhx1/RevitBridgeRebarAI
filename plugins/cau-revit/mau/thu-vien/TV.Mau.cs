// Màu thép 3 loại, làm nhạt dim/ghi chú. Quy ước: skill ban-ve-revit mục 4 và 6.
using Autodesk.Revit.DB;
namespace MoCau.ThuVien;

public enum LoaiThep { Chu, Dai, CauTao, CapDUL }

public static partial class TV
{
    public static readonly Color MauChu = new(0, 85, 195);      // thép chủ: xanh dương
    public static readonly Color MauDai = new(235, 125, 0);     // đai/giằng/xoắn: cam
    public static readonly Color MauCauTao = new(0, 140, 70);   // cấu tạo/mặt bên/lưới: xanh lá
    public static readonly Color MauCap = new(220, 0, 0);       // cáp DƯL: giữ đỏ

    public static Color MauCua(LoaiThep l) => l switch { LoaiThep.Chu => MauChu, LoaiThep.Dai => MauDai, LoaiThep.CauTao => MauCauTao, _ => MauCap };

    /// <summary>
    /// Đổi màu override của các filter "{tienTo}{Mark}" (vd "T2 - Màu thép ") ở mọi view đang dùng chúng, theo bảng Mark → loại.
    /// Chỉ đổi màu, giữ pattern. Trả (số lượt filter đổi, số view, các Mark chưa phân loại). Nguồn: mau-3, mo-mau-b, mau-di.
    /// Gọi trong Transaction.
    /// </summary>
    public static (int nFilter, int nView, List<string> chuaPhanLoai) Ap3MauThep(Document d, string tienTo, IDictionary<string, LoaiThep> loai)
    {
        string pre = Nf(tienTo);
        var filters = new FilteredElementCollector(d).OfClass(typeof(ParameterFilterElement)).Cast<ParameterFilterElement>()
            .Where(f => Nf(f.Name).StartsWith(pre)).ToDictionary(f => f.Id, f => Nf(f.Name).Substring(pre.Length).Trim());
        int nv = 0, nf = 0;
        foreach (var v in new FilteredElementCollector(d).OfClass(typeof(View)).Cast<View>().ToList())
        {
            ICollection<ElementId> fs; try { if (!v.AreGraphicsOverridesAllowed()) continue; fs = v.GetFilters(); } catch { continue; }
            var mine = fs.Where(filters.ContainsKey).ToList(); if (mine.Count == 0) continue; nv++;
            foreach (var fid in mine)
            {
                if (!loai.TryGetValue(filters[fid], out var l)) continue;
                var og = v.GetFilterOverrides(fid); var c = MauCua(l);
                og.SetProjectionLineColor(c); og.SetCutLineColor(c);
                if (og.SurfaceForegroundPatternColor.IsValid || og.SurfaceForegroundPatternId != ElementId.InvalidElementId) og.SetSurfaceForegroundPatternColor(c);
                if (og.CutForegroundPatternColor.IsValid || og.CutForegroundPatternId != ElementId.InvalidElementId) og.SetCutForegroundPatternColor(c);
                if (og.SurfaceBackgroundPatternColor.IsValid) og.SetSurfaceBackgroundPatternColor(c);
                if (og.CutBackgroundPatternColor.IsValid) og.SetCutBackgroundPatternColor(c);
                v.SetFilterOverrides(fid, og); nf++;
            }
        }
        return (nf, nv, filters.Values.Where(m => !loai.ContainsKey(m)).Distinct().ToList());
    }

    /// <summary>Bảng Mark → loại từ 3 chuỗi Mark cách nhau bởi dấu cách (như danh sách trong du-an/<tên cầu>.md mục 3).</summary>
    public static Dictionary<string, LoaiThep> BangLoai(string chu, string dai, string cauTao)
    {
        var r = new Dictionary<string, LoaiThep>();
        foreach (var (s, l) in new[] { (chu, LoaiThep.Chu), (dai, LoaiThep.Dai), (cauTao, LoaiThep.CauTao) })
            foreach (var m in (s ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)) r[Nf(m)] = l;
        return r;
    }

    static readonly BuiltInCategory[] CatGhiChu = { BuiltInCategory.OST_Dimensions, BuiltInCategory.OST_SpotElevations, BuiltInCategory.OST_SpotCoordinates,
        BuiltInCategory.OST_SpotSlopes, BuiltInCategory.OST_TextNotes, BuiltInCategory.OST_RebarTags };

    /// <summary>
    /// Làm nhạt dim, cao độ, chữ, tag thép trong view: nét 1, xám (mặc định 110). Override TỪNG phần tử vì Revit bỏ qua
    /// SetCategoryOverrides cho Dimensions/Text Notes. Ghi dòng hoàn tác "ann	view	id	nét cũ	màu cũ" vào nhatKy. Nguồn: net-2d.
    /// Gọi trong Transaction.
    /// </summary>
    public static int LamNhatGhiChu(Document d, View v, List<string> nhatKy, byte xam = 110)
    {
        var ids = CatGhiChu.Select(bc => (long)bc).ToHashSet(); var gray = new Color(xam, xam, xam); int n = 0;
        foreach (var e in new FilteredElementCollector(d, v.Id).WhereElementIsNotElementType()
                     .Where(e => e.OwnerViewId == v.Id && e.Category != null && ids.Contains(e.Category.Id.Value)).ToList())
        {
            var og = v.GetElementOverrides(e.Id);
            nhatKy?.Add($"ann\t{v.Id}\t{e.Id}\t{og.ProjectionLineWeight}\t{(og.ProjectionLineColor.IsValid ? $"{og.ProjectionLineColor.Red},{og.ProjectionLineColor.Green},{og.ProjectionLineColor.Blue}" : "-")}");
            og.SetProjectionLineWeight(1); og.SetProjectionLineColor(gray);
            try { v.SetElementOverrides(e.Id, og); n++; } catch { }
        }
        return n;
    }

    /// <summary>
    /// Đặt màu dim, cao độ, chữ, tag thép trong view (hoặc tờ) — thường là đen theo quy ước du-an. Override TỪNG phần tử,
    /// giữ nét, tắt halftone. Ghi dòng hoàn tác "mau	view	id	màu cũ	halftone cũ" vào nhatKy.
    /// Nguồn: job đổi màu dim/chữ. Gọi trong Transaction.
    /// </summary>
    public static int ToMauChuThich(Document d, View v, Color mau, List<string> nhatKy = null)
    {
        var ids = CatGhiChu.Select(bc => (long)bc).ToHashSet(); int n = 0;
        foreach (var e in new FilteredElementCollector(d, v.Id).WhereElementIsNotElementType()
                     .Where(e => e.OwnerViewId == v.Id && e.Category != null && ids.Contains(e.Category.Id.Value)).ToList())
        {
            var og = v.GetElementOverrides(e.Id); var c = og.ProjectionLineColor;
            if (c.IsValid && c.Red == mau.Red && c.Green == mau.Green && c.Blue == mau.Blue && !og.Halftone) continue;
            nhatKy?.Add($"mau\t{v.Id}\t{e.Id}\t{(c.IsValid ? $"{c.Red},{c.Green},{c.Blue}" : "-")}\t{og.Halftone}");
            og.SetProjectionLineColor(mau); og.SetHalftone(false);
            try { v.SetElementOverrides(e.Id, og); n++; } catch { }
        }
        return n;
    }
}
