// Chọn và zoom tới phần tử theo id (danh sách lỗi của kiem_thep/kiem_to). Gọi qua <plugin>/tools/chon.py.
// Không sửa mô hình. ids.txt: mỗi dòng một id. Ghi ket-qua.txt. (Ý tưởng: id bấm được để chọn + zoom trong ClaudeRevit.)
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using MoCau.ThuVien;
namespace MoCau;

public class ReviewEntry
{
    public static void BuildThenReview(Application app, string path, string work)
    {
        var o = new List<string>();
        try
        {
            var d = TV.MoDoc(app, path);
            var ui = new UIApplication(app).ActiveUIDocument;
            if (ui == null || !string.Equals(ui.Document.PathName, path, StringComparison.OrdinalIgnoreCase))
                throw new Exception("File đang hiện trên màn hình Revit không phải file yêu cầu — chuyển sang cửa sổ của file đó rồi chạy lại.");
            var ids = File.ReadAllLines(Path.Combine(work, "ids.txt")).Select(s => s.Trim()).Where(s => long.TryParse(s, out _))
                .Select(s => new ElementId(long.Parse(s))).Distinct().ToList();
            var co = ids.Where(id => d.GetElement(id) != null).ToList();
            o.Add($"CHỌN {co.Count}/{ids.Count} phần tử" + (co.Count < ids.Count ? $" (không còn: {string.Join(",", ids.Except(co).Take(10))})" : ""));
            ui.Selection.SetElementIds(co);
            if (co.Count > 0) { ui.ShowElements(co); o.Add($"Đã zoom trong view \"{ui.ActiveView.Name}\" (phần tử bị ẩn trong view này thì Revit chuyển/hỏi view khác)."); }
        }
        catch (Exception ex) { o.Add("LỖI " + ex.Message); }
        File.WriteAllLines(Path.Combine(work, "ket-qua.txt"), o);
    }
}
