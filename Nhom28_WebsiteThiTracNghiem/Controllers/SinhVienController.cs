using Nhom28_WebsiteThiTracNghiem.Models;
using Nhom28_WebsiteThiTracNghiem.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.Mvc;



namespace Nhom28_WebsiteThiTracNghiem.Controllers
{
    public class SinhVienController : Controller
    {
        // GET: SinhVien
        QuanLyThiTracNghiemDataContext db = new QuanLyThiTracNghiemDataContext();
        // Hàm lấy UserID từ session
        private string GetUserID()
        {
            var userID = Session["UserID"] as string;
            if (string.IsNullOrEmpty(userID))
            {
                RedirectToAction("Login", "Account");
                return null;
            }
            return userID;
        }

        // Kiểm tra quyền học sinh
        private bool IsHocSinh()
        {
            string userID = GetUserID();
            if (string.IsNullOrEmpty(userID)) return false;

            var user = db.NGUOIDUNGs.FirstOrDefault(u => u.UserID == userID);
            if (user == null) return false;

            return user.TenDangNhap.ToLower().Contains("hs");
        }

        // Trang chính: danh sách đề thi
        public ActionResult Index()
        {
            string userID = GetUserID();
            if (string.IsNullOrEmpty(userID)) return RedirectToAction("Login", "Account");

            var dsDeThi = db.DETHIs.ToList();
            return View(dsDeThi);
        }

        // Hồ sơ sinh viên
        public ActionResult thongtin()
        {
            string userID = GetUserID();
            if (string.IsNullOrEmpty(userID)) return RedirectToAction("Login", "Account");

            var user = db.NGUOIDUNGs.FirstOrDefault(u => u.UserID == userID);
            return View(user);
        }

        // Danh sách bài thi
        public ActionResult DanhSachBaiThi()
        {
            string userID = GetUserID();
            if (!IsHocSinh())
                return Content("Bạn không có quyền truy cập.");

            var dsDeThi = db.DETHIs.ToList();
            return View(dsDeThi);
        }

        // Lịch thi
        public ActionResult LichThi()
        {

            string userID = GetUserID();
            if (!IsHocSinh())
                return Content("Bạn không có quyền truy cập.");

            var lopIDs = db.NGUOIDUNG_LOPs
                           .Where(sv => sv.UserID == userID)
                           .Select(sv => sv.LopID)
                           .ToList();

            var lichThi = db.LICHTHIs
                            .Where(l => lopIDs.Contains(l.LopID))
                            .Select(l => new LichThiViewModel
                            {
                                LichThiID = l.LichThiID,
                                DeThiID = l.DeThiID,
                                LopID = l.LopID,
                                NgayThi = l.NgayThi,
                                GioBatDau = l.GioBatDau,
                                GioKetThuc = l.GioKetThuc,
                                HinhThuc = l.HinhThuc
                            })
                            .OrderBy(l => l.NgayThi)
                            .ToList();

            return View(lichThi);
        }

        // Lịch sử điểm
        public ActionResult LichSuThi()
        {
            string userID = GetUserID();
            if (!IsHocSinh())
                return Content("Bạn không có quyền truy cập.");

            var lichSu = db.BAILAMs
                           .Where(b => b.UserID == userID)
                           .OrderByDescending(b => b.ThoiGianNop)
                           .ToList();

            return View(lichSu);
        }

        // Thông báo
        public ActionResult ThongBao()
        {
            string userID = GetUserID();
            if (string.IsNullOrEmpty(userID)) return RedirectToAction("Login", "Account");

            return View();
        }

        // Trợ giúp
        public ActionResult Help()
        {
            string userID = GetUserID();
            if (string.IsNullOrEmpty(userID)) return RedirectToAction("Login", "Account");

            return View();
        }

        // Vào làm bài
        public ActionResult LamBai(string id)
        {
            string userID = GetUserID();
            if (!IsHocSinh())
                return Content("Bạn không có quyền làm bài.");

            var deThi = db.DETHIs.SingleOrDefault(d => d.DeThiID == id);
            if (deThi == null) return HttpNotFound();

            var cauHoi = db.CHITIET_DETHIs
                .Where(ct => ct.DeThiID == id)
                .Select(ct => new CauHoiLamBaiVM
                {
                    CauHoiID = ct.CAUHOI.CauHoiID,
                    NoiDung = ct.CAUHOI.NoiDung,
                    DapAns = ct.CAUHOI.DAPANs.Select(d => new DapAnVM
                    {
                        DapAnID = d.DapAnID,
                        NoiDungDapAn = d.NoiDungDapAn,
                        Dung = d.Dung ?? false
                    }).ToList()
                }).ToList();

            ViewBag.DeThiID = id;
            ViewBag.ThoiGian = deThi.ThoiGian;

            return View(cauHoi);
        }

        [HttpPost]
        public ActionResult NopBai(FormCollection f)
        {
            string userID = GetUserID();
            if (!IsHocSinh())
                return Content("Bạn không có quyền nộp bài.");

            string deThiID = f["DeThiID"];
            var deThi = db.DETHIs.SingleOrDefault(x => x.DeThiID == deThiID);
            if (deThi == null) return HttpNotFound();

            BAILAM baiLam = new BAILAM
            {
                UserID = userID,
                DeThiID = deThiID,
                ThoiGianBatDau = DateTime.Now,
                ThoiGianNop = DateTime.Now
            };
            db.BAILAMs.InsertOnSubmit(baiLam);
            db.SubmitChanges();

            var cauHoiList = db.CHITIET_DETHIs
                                .Where(x => x.DeThiID == deThiID)
                                .Select(x => x.CAUHOI)
                                .ToList();

            int tongSoCau = cauHoiList.Count;
            decimal diemMotCau = 10m / (tongSoCau > 0 ? tongSoCau : 1);
            int soDung = 0;

            foreach (var cau in cauHoiList)
            {
                string dapAnChon = f[cau.CauHoiID];
                if (string.IsNullOrEmpty(dapAnChon)) continue;

                bool dungSai = cau.DAPANs.Any(d => d.DapAnID == dapAnChon && d.Dung == true);
                if (dungSai) soDung++;

                db.CHITIET_BAILAMs.InsertOnSubmit(new CHITIET_BAILAM
                {
                    BaiLamID = baiLam.BaiLamID,
                    CauHoiID = cau.CauHoiID,
                    DapAnChon = dapAnChon,
                    DungSai = dungSai
                });
            }

            baiLam.Diem = Math.Round(diemMotCau * soDung, 2);
            baiLam.ThoiGianLam = (int)((baiLam.ThoiGianNop - baiLam.ThoiGianBatDau)?.TotalMinutes ?? 0);

            db.SubmitChanges();

            return RedirectToAction("KetQua", new { id = baiLam.BaiLamID });
        }

        // Xem kết quả
        public ActionResult KetQua(string id)
        {
            string userID = GetUserID();
            if (!IsHocSinh())
                return Content("Bạn không có quyền xem kết quả.");

            var baiLam = db.BAILAMs.SingleOrDefault(x => x.BaiLamID == id);
            if (baiLam == null) return HttpNotFound();

            var chiTiet = db.CHITIET_BAILAMs
                .Where(x => x.BaiLamID == id)
                .Select(x => new ChiTietBaiLamVM
                {
                    CauHoiID = x.CauHoiID,
                    NoiDungCauHoi = x.CAUHOI.NoiDung,
                    DapAnChon = x.DapAnChon,
                    DungSai = x.DungSai ?? false
                }).ToList();

            var model = new KetQuaBaiThiVM
            {
                BaiLam = baiLam,
                ChiTiet = chiTiet,
                Diem = baiLam.Diem ?? 0
            };

            return View(model);
        }
    }

}