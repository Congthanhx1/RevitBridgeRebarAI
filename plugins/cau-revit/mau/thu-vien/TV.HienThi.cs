// Chép trạng thái hiển thị giữa các view.
using Autodesk.Revit.DB;
namespace MoCau.ThuVien;

public static partial class TV
{
    /// <summary>
    /// Chép trạng thái ẩn/hiện riêng phần tử (Hide in View) và override đồ hoạ của các phần tử ids từ view nguồn sang view đích
    /// (ví dụ mặt nước DirectShape từ view A3 sang view A1 cùng bước thi công). Ghi "anhien	view	id	ẩn cũ" vào nhatKy.
    /// Trả số phần tử đã đổi ẩn/hiện. Nguồn: job mặt nước. Gọi trong Transaction.
    /// </summary>
    public static int ChepAnHien(Document d, View nguon, View dich, IEnumerable<ElementId> ids, List<string> nhatKy = null, bool chepOverride = true)
    {
        var an = new List<ElementId>(); var hien = new List<ElementId>();
        foreach (var id in ids)
        {
            var e = d.GetElement(id); if (e == null) continue;
            bool h0 = e.IsHidden(nguon), h1 = e.IsHidden(dich);
            nhatKy?.Add($"anhien\t{dich.Id}\t{id}\t{h1}");
            if (h0 && !h1 && e.CanBeHidden(dich)) an.Add(id);
            if (!h0 && h1) hien.Add(id);
            if (chepOverride) dich.SetElementOverrides(id, nguon.GetElementOverrides(id));
        }
        if (hien.Count > 0) dich.UnhideElements(hien);
        if (an.Count > 0) dich.HideElements(an);
        return an.Count + hien.Count;
    }
}
