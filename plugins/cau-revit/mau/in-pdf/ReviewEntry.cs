// Mẫu cho tools/in_pdf.py — đừng sửa tay trong thư mục chạy. Tham số: tham-so.txt (khoá=giá trị, do in_pdf.py ghi).
//   to=<regex Số tờ>  khung=1|0  chat=Medium|High|Low  w=2  wv=6  lop=slope  tenkhung=khung ten
// 1) khung=1: khung tên DWG (ImportInstance có category chứa "tenkhung") -> đen, category nét w, lớp viền "lop" nét wv.
//    Chạy lại được (override tuyệt đối); ids.txt ghi để hoàn tác.
// 2) Xuất từng tờ: tờ không có gì ngoài khung (outline = hộp khung) -> ISO A1; còn lại ISO A0 (in_pdf.py cắt về A1).
//    View Realistic thành ảnh: A0 + High ngốn ~14 GB RAM -> mặc định Medium.
// 3) map.tsv: S<id>, "Số - Tên", hộp khung (mm, toạ độ tờ), outline tờ, khổ.
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System.Text;
using System.Text.RegularExpressions;
namespace MoCau;
public class ReviewEntry
{
    const double U = 304.8;
    public static void BuildThenReview(Application app, string path, string work)
    {
        var sb = new StringBuilder(); var ids = new StringBuilder(); var map = new StringBuilder();
        try
        {
            var ts = File.ReadAllLines(Path.Combine(work, "tham-so.txt")).Where(l => l.Contains('=')).ToDictionary(l => l[..l.IndexOf('=')].Trim(), l => l[(l.IndexOf('=') + 1)..].Trim());
            string G(string k, string md) => ts.TryGetValue(k, out var v) && v != "" ? v : md;
            var loc = new Regex(G("to", "A1")); bool khung = G("khung", "1") == "1";
            int w = int.Parse(G("w", "2")), wv = int.Parse(G("wv", "6")); string lop = G("lop", "slope"), tenKhung = G("tenkhung", "khung ten").ToLower();
            var chat = Enum.Parse<RasterQualityType>(G("chat", "Medium"), true);

            var d = app.Documents.Cast<Document>().First(x => string.Equals(x.PathName, path, StringComparison.OrdinalIgnoreCase));
            try { new UIApplication(app).ActiveUIDocument?.Selection.SetElementIds(new List<ElementId>()); } catch { } // khung xanh = đang chọn
            var sheets = new FilteredElementCollector(d).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().Where(s => !s.IsPlaceholder && loc.IsMatch(s.SheetNumber)).OrderBy(s => s.SheetNumber).ToList();
            if (sheets.Count == 0) sb.AppendLine($"KHONG CO TO khớp '{loc}'");
            ImportInstance Khung(ViewSheet s) => new FilteredElementCollector(d, s.Id).OfClass(typeof(ImportInstance)).Cast<ImportInstance>()
                .Where(i => i.Category != null && i.Category.Name.ToLower().Contains(tenKhung)).OrderByDescending(i => { var b = i.get_BoundingBox(s); return b == null ? 0 : (b.Max.X - b.Min.X) * (b.Max.Y - b.Min.Y); }).FirstOrDefault();

            if (khung)
            {
                using var t = new Transaction(d, "In PDF - Khung tên đen, viền đậm"); t.Start();
                foreach (var s in sheets)
                {
                    var ii = Khung(s); if (ii == null) continue; var cat = ii.Category;
                    s.SetElementOverrides(ii.Id, new OverrideGraphicSettings().SetProjectionLineColor(new Color(0, 0, 0))); ids.AppendLine($"elem {s.Id} {ii.Id}");
                    if (s.IsCategoryOverridable(cat.Id)) { s.SetCategoryOverrides(cat.Id, new OverrideGraphicSettings().SetProjectionLineWeight(w)); ids.AppendLine($"cat {s.Id} {cat.Id}"); }
                    foreach (Category sc in cat.SubCategories)
                        if (sc.Name == lop && s.IsCategoryOverridable(sc.Id)) { s.SetCategoryOverrides(sc.Id, new OverrideGraphicSettings().SetProjectionLineWeight(wv)); ids.AppendLine($"cat {s.Id} {sc.Id}"); }
                }
                t.Commit();
            }

            var tmp = Path.Combine(work, "tho"); Directory.CreateDirectory(tmp);
            foreach (var s in sheets)
            {
                var so = s.Outline; var kb = Khung(s)?.get_BoundingBox(s);
                double bx0 = kb?.Min.X ?? so.Min.U, by0 = kb?.Min.Y ?? so.Min.V, bx1 = kb?.Max.X ?? so.Max.U, by1 = kb?.Max.Y ?? so.Max.V;
                bool vua = kb != null && Math.Abs(bx0 - so.Min.U) * U < 1 && Math.Abs(by0 - so.Min.V) * U < 1 && Math.Abs(bx1 - so.Max.U) * U < 1 && Math.Abs(by1 - so.Max.V) * U < 1;
                var kho = vua ? ExportPaperFormat.ISO_A1 : ExportPaperFormat.ISO_A0;
                var o = new PDFExportOptions { Combine = true, FileName = "S" + s.Id.Value, PaperFormat = kho, PaperOrientation = PageOrientationType.Landscape, PaperPlacement = PaperPlacementType.Center, ZoomType = ZoomType.Zoom, ZoomPercentage = 100, ColorDepth = ColorDepthType.Color, RasterQuality = chat, HideCropBoundaries = true, HideScopeBoxes = true, HideReferencePlane = true, HideUnreferencedViewTags = true };
                bool ok = d.Export(tmp, new List<ElementId> { s.Id }, o);
                sb.AppendLine($"{(ok ? "OK " : "LOI")} {s.SheetNumber}\t{s.Name}\t{(vua ? "A1" : "A0")}{(kb == null ? "\t(không thấy khung DWG, cắt theo outline)" : "")}");
                map.AppendLine($"S{s.Id.Value}\t{s.SheetNumber} - {s.Name}\t{bx0 * U:F2}\t{by0 * U:F2}\t{bx1 * U:F2}\t{by1 * U:F2}\t{so.Min.U * U:F2}\t{so.Min.V * U:F2}\t{so.Max.U * U:F2}\t{so.Max.V * U:F2}\t{(kb == null ? 0 : 1)}");
            }
        }
        catch (Exception e) { sb.AppendLine("EXC " + e); }
        File.WriteAllText(Path.Combine(work, "map.tsv"), map.ToString());
        File.WriteAllText(Path.Combine(work, "ket-qua.txt"), sb.ToString());
        File.AppendAllText(Path.Combine(work, "ids.txt"), ids.ToString());
    }
}
