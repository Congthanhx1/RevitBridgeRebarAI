// Mẫu điểm vào cho <plugin>/tools/revit_chay.py. Chép cả thư mục vào thư mục job trong dự án rồi sửa Run().
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using System.Globalization;
using System.Text;
using MoCau.ThuVien;   // TV.P, TV.MoDoc, TV.TaoMatCat, TV.TaoTagThep, TV.Ap3MauThep, TV.GianChuDim… (xem <plugin>/mau/thu-vien/README.md)

namespace MoCau;

public class ReviewEntry
{
    const double U = 304.8;                                   // mm trên 1 ft (đơn vị nội bộ Revit)
    static XYZ P(double x, double y, double z) => new(x / U, y / U, z / U);   // toạ độ mm -> XYZ
    static string N(double a, int n = 0) => a.ToString("N" + n, CultureInfo.GetCultureInfo("vi-VN"));

    public static void BuildThenReview(Application app, string path, string work)
    {
        try { Run(app, path, work); }
        catch (Exception ex) { File.WriteAllText(Path.Combine(work, "error.txt"), ex.ToString()); throw; }
    }

    static void Run(Application app, string path, string work)
    {
        var doc = new UIApplication(app).ActiveUIDocument.Document;
        if (!string.Equals(doc.PathName, path, StringComparison.OrdinalIgnoreCase))
            throw new Exception($"Revit đang mở {doc.PathName}, không phải {path}");

        // 1) ĐỌC: thống kê thép theo Partition (ví dụ "F9") -> số thanh, tổng chiều dài tim.
        var sb = new StringBuilder("Partition;Ø;SoThanh;TongL_m\n");
        var bars = new FilteredElementCollector(doc).OfClass(typeof(Rebar)).Cast<Rebar>().ToList();
        foreach (var g in bars.GroupBy(r => r.LookupParameter("Partition")?.AsString() ?? "?").OrderBy(g => g.Key))
        {
            double len = 0; int n = 0; double dia = 0;
            foreach (var r in g)
            {
                dia = r.get_Parameter(BuiltInParameter.REBAR_BAR_DIAMETER).AsDouble() * U;
                n += r.Quantity;
                len += r.TotalLength * U / 1000;
            }
            sb.AppendLine($"{g.Key};{dia:0};{n};{len:0.00}");
        }
        File.WriteAllText(Path.Combine(work, "thong-ke.csv"), sb.ToString(), Encoding.UTF8);

        // 2) SỬA (nếu cần): luôn trong Transaction, ngay trong file đang mở.
        //    KHÔNG doc.Save()/SaveAs — Chủ dự án tự Ctrl+S (skill ban-ve-revit mục 0).
        // using (var tx = new Transaction(doc, "Cau - ...")) { tx.Start(); ... tx.Commit(); }

        File.WriteAllText(Path.Combine(work, "ok.txt"), $"{DateTime.Now:s} {bars.Count} rebar elements");
    }
}
