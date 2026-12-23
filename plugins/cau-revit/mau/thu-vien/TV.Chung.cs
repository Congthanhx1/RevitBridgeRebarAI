// Thư viện C# dùng chung cho các job Revit 2027 của dự án cầu (namespace MoCau.ThuVien, lớp tĩnh TV).
// Nạp vào job: thêm <Compile Include="$(ThuVien)*.cs" /> vào .csproj (biến $(ThuVien) do tools/revit_chay.py truyền khi build),
// rồi `using MoCau.ThuVien;` và gọi TV.Xxx(...). Danh sách hàm: README.md cùng thư mục.
using System.Text;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
namespace MoCau.ThuVien;

public static partial class TV
{
    /// <summary>mm trên 1 ft (đơn vị nội bộ Revit).</summary>
    public const double U = 304.8;

    /// <summary>Toạ độ mm → XYZ (ft).</summary>
    public static XYZ P(double x, double y, double z = 0) => new(x / U, y / U, z / U);

    /// <summary>Chuẩn hoá Unicode dựng sẵn (tên view/filter tiếng Việt có thể là tổ hợp). Nguồn: mau-3.</summary>
    public static string Nf(string s) => (s ?? "").Normalize(NormalizationForm.FormC);

    /// <summary>Lấy đúng document theo đường dẫn; khác file yêu cầu thì ném lỗi (không sửa nhầm mô hình). Nguồn: mọi job.</summary>
    public static Document MoDoc(Application app, string path) =>
        app.Documents.Cast<Document>().FirstOrDefault(x => string.Equals(x.PathName, path, StringComparison.OrdinalIgnoreCase))
        ?? throw new Exception($"Revit không mở {path}");

    /// <summary>Mark (ALL_MODEL_MARK) đã chuẩn hoá. Nguồn: tag-xm.</summary>
    public static string Mark(Element e) => Nf(e.get_Parameter(BuiltInParameter.ALL_MODEL_MARK)?.AsString());

    /// <summary>Partition của thanh thép. Nguồn: tag-xm.</summary>
    public static string Partition(Element e) => Nf(e.get_Parameter(BuiltInParameter.NUMBER_PARTITION_PARAM)?.AsString());

    /// <summary>View theo tên (không lấy template).</summary>
    public static T ViewTen<T>(Document d, string ten) where T : View =>
        new FilteredElementCollector(d).OfClass(typeof(T)).Cast<T>().FirstOrDefault(v => !v.IsTemplate && Nf(v.Name) == Nf(ten));

    /// <summary>Tờ theo số tờ.</summary>
    public static ViewSheet To(Document d, string soTo) =>
        new FilteredElementCollector(d).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().FirstOrDefault(s => s.SheetNumber == soTo);

    /// <summary>Điểm mô hình → điểm trên tờ (ft giấy) qua viewport. Nguồn: tag-xm (ToSheet).</summary>
    public static XYZ RaTo(View v, Viewport vp, XYZ p)
    {
        var t = v.GetModelToProjectionTransforms()[0].GetModelToProjectionTransform();
        return vp.GetProjectionToSheetTransform().OfPoint(t.OfPoint(p));
    }

    /// <summary>Bề rộng ký tự Arial theo em (để ước bề rộng chữ: Σ × cỡ / 0,716). Nguồn: a3-tru (CW).</summary>
    public static double BeRongEm(char c)
    {
        if (char.IsDigit(c)) return 0.556;
        switch (c) { case '@': return 1.015; case '=': return 0.584; case '-': return 0.333; case '.': case ',': case ' ': case '/': case 'I': return 0.278; case '(': case ')': return 0.333; case 'x': return 0.5; }
        if (char.IsUpper(c)) return 0.70; if (char.IsLower(c)) return 0.53; return 0.6;
    }

    /// <summary>Bề rộng chữ trên giấy (mm) với cỡ chữ Revit (mm, ≈ cao chữ hoa) và hệ số rộng.</summary>
    public static double BeRongChu(string s, double coMm, double heSoRong = 1.0) => (s ?? "").Sum(BeRongEm) * coMm * heSoRong / 0.716;
}
