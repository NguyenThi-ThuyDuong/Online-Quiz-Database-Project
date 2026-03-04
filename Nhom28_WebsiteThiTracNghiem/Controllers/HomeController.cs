using Nhom28_WebsiteThiTracNghiem.Models;
using Nhom28_WebsiteThiTracNghiem.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;


namespace Nhom28_WebsiteThiTracNghiem.Controllers
{
    public class HomeController : Controller
    {
        QuanLyThiTracNghiemDataContext db = new QuanLyThiTracNghiemDataContext();
        public ActionResult Index(string monHocId)
        {
            // 1. Khởi tạo truy vấn
            var dsDeThi = db.DETHIs.AsQueryable();

            // 2. Lọc theo môn học nếu có
            if (!string.IsNullOrEmpty(monHocId))
            {
                dsDeThi = dsDeThi.Where(d => d.MonHocID == monHocId); // Lưu ý: Tên cột phải khớp với DB (MaMH)
            }

            // 3. Sắp xếp theo ngày tạo mới nhất và LẤY 4 BẢN GHI
            var model = dsDeThi.OrderByDescending(d => d.NgayTao)
                               .Take(4)
                               .Select(d => new DeThiViewModel
                               {
                                   DeThiID = d.DeThiID,
                                   TenDeThi = d.TenDe,
                                   TenMon = d.MONHOC.TenMonHoc,
                                   SoLuongCauHoi = d.TongSoCau ?? 0
                               }).ToList();

            //4.Chuẩn bị dữ liệu cho Dropdown lọc
            ViewBag.MonHocList = db.MONHOCs.ToList();
            ViewBag.CurrentMonHoc = monHocId;

            return View(model);
        }


        public ActionResult DanhSachBaiThi(string monHocId, int? page)
        {
            int pageSize = 6; // Số lượng đề thi mỗi trang
            int pageNumber = (page ?? 1); // Trang hiện tại

            // 1. Lấy truy vấn gốc
            var query = db.DETHIs.AsQueryable();

            // 2. Lọc theo môn học
            if (!string.IsNullOrEmpty(monHocId))
            {
                query = query.Where(d => d.MonHocID == monHocId);
            }

            // 3. Tính toán phân trang
            int totalItems = query.Count(); // Tổng số đề thi sau khi lọc
            var dsDeThi = query.OrderBy(d => d.DeThiID)
                               .Skip((pageNumber - 1) * pageSize) // Bỏ qua các mục của trang trước
                               .Take(pageSize) // Lấy đúng 6 mục
                               .ToList();

            // 4. Gửi dữ liệu bổ trợ ra View qua ViewBag
            ViewBag.MonHocList = db.MONHOCs.ToList();
            ViewBag.CurrentMonHoc = monHocId;

            // Các thông số để vẽ nút phân trang
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
            ViewBag.CurrentPage = pageNumber;

            return View(dsDeThi);
        }

        public ActionResult GioiThieu()
        {
            return View();
        }
        public ActionResult ChinhSach()
        {
            return View();
        }

        // Trang tĩnh

    }


}
