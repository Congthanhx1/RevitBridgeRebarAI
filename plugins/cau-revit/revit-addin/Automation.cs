using System.Reflection;
using System.Runtime.Loader;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;

namespace MoCau;

/// <summary>
/// Bootstrap: trong sự kiện Idling, đọc review-request.txt (dll, rvt, thư mục job[, "thu"]) rồi gọi
/// MoCau.ReviewEntry.BuildThenReview(app, rvt, work). Ghi số phần tử thêm/sửa/xoá theo category vào work/thay-doi.txt.
/// Dòng 4 = "thu": chạy thử — bọc cả job trong TransactionGroup rồi RollBack (mô hình không đổi), báo vào work/chay-thu.txt.
/// (Ý tưởng dry run lấy từ revitbridge/revit-bridge.)
/// </summary>
public class Automation : IExternalApplication
{
    private static readonly string Root = Path.GetDirectoryName(typeof(Automation).Assembly.Location)!;
    private static readonly string Marker = Path.Combine(Root, "review-request.txt");
    private static readonly string Log = Path.Combine(Root, "startup-log.txt");
    public const string PhienBan = "2";   // revit_chay.py đọc dòng "bootstrap v2" trong log để biết có chạy thử được không

    public Result OnStartup(UIControlledApplication application)
    {
        File.AppendAllText(Log, $"Revit registered the builder (bootstrap v{PhienBan}).\n");
        application.Idling += ExecutePendingBuild;
        return Result.Succeeded;
    }

    public Result OnShutdown(UIControlledApplication application)
    {
        application.Idling -= ExecutePendingBuild;
        return Result.Succeeded;
    }

    private static void ExecutePendingBuild(object sender, IdlingEventArgs args)
    {
        if (sender is not UIApplication ui || !File.Exists(Marker))
            return;
        var request = File.ReadAllLines(Marker);
        if (request.Length < 3)
            return;
        File.Delete(Marker);
        bool thu = request.Length > 3 && request[3].Trim() == "thu";
        string work = request[2];
        File.AppendAllText(Log, $"Starting {request[0]}{(thu ? " (chay thu)" : "")}\n");

        var them = new Dictionary<string, int>(); var sua = new Dictionary<string, int>(); int xoa = 0;
        void Dem(Dictionary<string, int> dd, Document doc, IEnumerable<ElementId> ids)
        {
            foreach (var id in ids) { var k = doc.GetElement(id)?.Category?.Name ?? "(khác)"; dd[k] = dd.TryGetValue(k, out var n) ? n + 1 : 1; }
        }
        void KhiDoi(object s, DocumentChangedEventArgs e)
        {
            var doc = e.GetDocument();
            if (!string.Equals(doc.PathName, request[1], StringComparison.OrdinalIgnoreCase)) return;
            Dem(them, doc, e.GetAddedElementIds()); Dem(sua, doc, e.GetModifiedElementIds()); xoa += e.GetDeletedElementIds().Count;
        }

        var app = ui.Application;
        var context = new AssemblyLoadContext("MoCau-" + Guid.NewGuid(), isCollectible: true);
        TransactionGroup tg = null;
        app.DocumentChanged += KhiDoi;
        try
        {
            if (thu)
            {
                var doc = app.Documents.Cast<Document>().FirstOrDefault(x => string.Equals(x.PathName, request[1], StringComparison.OrdinalIgnoreCase))
                          ?? throw new InvalidOperationException($"Revit không mở {request[1]}");
                tg = new TransactionGroup(doc, "Chạy thử (hoàn tác)"); tg.Start();
            }
            var assembly = context.LoadFromAssemblyPath(request[0]);
            assembly.GetType("MoCau.ReviewEntry", throwOnError: true)!
                .GetMethod("BuildThenReview", BindingFlags.Static | BindingFlags.Public)!
                .Invoke(null, new object[] { app, request[1], work });
            File.AppendAllText(Log, thu ? "Build and review finished (chay thu, da hoan tac).\n" : "Build and review finished.\n");
        }
        catch (Exception ex)
        {
            File.AppendAllText(Log, $"{ex}\n");
        }
        finally
        {
            app.DocumentChanged -= KhiDoi;
            if (tg != null) { try { if (tg.HasStarted()) tg.RollBack(); } catch (Exception ex) { File.AppendAllText(Log, $"RollBack loi: {ex.Message}\n"); } tg.Dispose(); }
            try
            {
                string Bang(Dictionary<string, int> dd) => string.Join("\n", dd.OrderByDescending(k => k.Value).Select(k => $"  {k.Key}: {k.Value}"));
                File.WriteAllText(Path.Combine(work, thu ? "chay-thu.txt" : "thay-doi.txt"),
                    (thu ? "CHẠY THỬ — mọi thay đổi dưới đây ĐÃ HOÀN TÁC, mô hình không đổi.\n" : "") +
                    $"THÊM {them.Values.Sum()}\n{Bang(them)}\nSỬA {sua.Values.Sum()}\n{Bang(sua)}\nXOÁ {xoa}\n");
            }
            catch { }
            context.Unload();
        }
    }
}
