using Nhom28_WebsiteThiTracNghiem.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace Nhom28_WebsiteThiTracNghiem.Controllers
{

    public class AccountController : Controller
    {
        QuanLyThiTracNghiemDataContext db = new QuanLyThiTracNghiemDataContext();
        // GET: Account

        //  ĐĂNG NHẬP

        [HttpGet]
        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string TenDangNhap, string MatKhau)
        {
            if (string.IsNullOrEmpty(TenDangNhap) || string.IsNullOrEmpty(MatKhau))
            {
                ViewBag.Error = "Vui lòng nhập tên đăng nhập và mật khẩu!";
                return View();
            }

            try
            {
                var user = db.usp_DangNhap(TenDangNhap).FirstOrDefault();
                if (user == null)
                {
                    ViewBag.Error = "Tài khoản không tồn tại!";
                    return View();
                }

                if (user.MatKhau != MatKhau)
                {
                    ViewBag.Error = "Mật khẩu không chính xác!";
                    return View();
                }

                // Lưu session
                Session["UserID"] = user.UserID; // NDxxxxx
                Session["NguoiDungID"] = user.ID;
                Session["TenDangNhap"] = user.TenDangNhap;
                Session["TenHienThi"] = user.HoTen;
                Session["VaiTro"] = user.TenVaiTro?.Trim();

                // Nếu TenDangNhap có chữ "hs" -> học sinh
                if (user.TenDangNhap.ToLower().Contains("hs"))
                {
                    return RedirectToAction("Index", "Home");
                }

                // Các role khác
                switch (user.TenVaiTro.Trim())
                {
                    case "Admin":
                        return RedirectToAction("TrangChu", "Admin");
                    case "Giáo Vien":
                        return RedirectToAction("TrangChu", "GiaoVien");
                    default:
                        return RedirectToAction("Index", "Home");
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Lỗi đăng nhập: " + ex.Message;
                return View();
            }
        }


        // ĐĂNG KÝ

        [HttpGet]
        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(string TenDangNhap, string Email,
                                     string MatKhau, string XacNhanMatKhau, string HoTen)
        {
            if (string.IsNullOrEmpty(TenDangNhap) || string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(MatKhau))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ thông tin!";
                return View();
            }

            if (MatKhau != XacNhanMatKhau)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp!";
                return View();
            }

            try
            {
                var result = db.usp_DangKyNguoiDung(
                    TenDangNhap,
                    Email,
                    MatKhau,
                    HoTen,
                    null,
                    null,
                    null,
                    null
                ).FirstOrDefault();

                if (result != null && result.Result == 1)
                {
                    TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                    return RedirectToAction("Login");
                }
                else
                {
                    ViewBag.Error = result?.Message ?? "Đăng ký thất bại!";
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Lỗi hệ thống: " + ex.Message;
            }

            return View();
        }

        //  ĐĂNG XUẤT

        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Login");
        }

        public ActionResult AccessDenied()
        {
            return View();
        }

        // HÀM MAPPING SQL LOGIN THEO ROLE

        private string GetSQLLoginByRole(string roleName)
        {
            switch (roleName)
            {
                case "Admin":
                    return "AdminLogin";

                case "GiaoVien":
                    return "GiaoVienLogin";  // Tùy bạn nếu mỗi GV có 1 login thì sửa thành dynamic

                case "HocSinh":
                    return "HocSinhLogin";

                default:
                    return "HocSinhLogin";
            }
        }


        // HÀM BUILD CONNECTION STRING SQL

        private string BuildConnectionString(string login, string password)
        {
            return $"Data Source=MTKIMCHIDAY;Initial Catalog=QL_THI_TRACNGHIEM_BAOCAO;User ID={login};Password={password}";
        }

        public ActionResult HoSo()
        {
            if (Session["NguoiDungID"] == null)
            {
                return RedirectToAction("Login");
            }

            HoSoViewModel model = new HoSoViewModel
            {
                ID = (int)Session["NguoiDungID"],
                TenDangNhap = Session["TenDangNhap"]?.ToString(),
                HoTen = Session["TenHienThi"]?.ToString(),
                Email = Session["Email"]?.ToString(),
                VaiTro = Session["VaiTro"]?.ToString()
            };

            return View(model);
        }
        [HttpGet]
        public ActionResult EditProfile()
        {
            if (Session["NguoiDungID"] == null)
                return RedirectToAction("Login");

            EditProfileViewModel model = new EditProfileViewModel
            {
                ID = (int)Session["NguoiDungID"],
                HoTen = Session["TenHienThi"]?.ToString(),
                Email = Session["Email"]?.ToString()
            };

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditProfile(EditProfileViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var user = db.NGUOIDUNGs.FirstOrDefault(x => x.ID == model.ID);

                if (user == null)
                {
                    ViewBag.Error = "Không tìm thấy người dùng!";
                    return View(model);
                }

                // Cập nhật
                user.HoTen = model.HoTen;
                user.Email = model.Email;

                db.SubmitChanges();

                // Update SESSION
                Session["TenHienThi"] = model.HoTen;
                Session["Email"] = model.Email;

                TempData["Success"] = "Cập nhật hồ sơ thành công!";
                return RedirectToAction("HoSo");
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Lỗi: " + ex.Message;
                return View(model);
            }
        }
        [HttpGet]
        public ActionResult ChangePassword()
        {
            if (Session["NguoiDungID"] == null)
                return RedirectToAction("Login");

            ChangePasswordViewModel model = new ChangePasswordViewModel
            {
                ID = (int)Session["NguoiDungID"]
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (model.NewPassword != model.ConfirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp!";
                return View(model);
            }

            try
            {
                var user = db.NGUOIDUNGs.FirstOrDefault(x => x.ID == model.ID);

                if (user == null)
                {
                    ViewBag.Error = "Không tìm thấy người dùng!";
                    return View(model);
                }

                // Kiểm tra mật khẩu cũ
                if (user.MatKhau != model.OldPassword)
                {
                    ViewBag.Error = "Mật khẩu cũ không đúng!";
                    return View(model);
                }

                // Cập nhật mật khẩu mới
                user.MatKhau = model.NewPassword;
                db.SubmitChanges();

                TempData["Success"] = "Đổi mật khẩu thành công!";
                return RedirectToAction("HoSo");
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Lỗi: " + ex.Message;
                return View(model);
            }
        }
        public ActionResult LichSuThi()
        {
            if (Session["NguoiDungID"] == null)
                return RedirectToAction("Login");

            // Lấy UserID dạng chuỗi NDxxxxx
            string userId = db.NGUOIDUNGs
                             .Where(n => n.ID == (int)Session["NguoiDungID"])
                             .Select(n => n.UserID)
                             .FirstOrDefault();

            var data = (from b in db.BAILAMs
                        join d in db.DETHIs on b.DeThiID equals d.DeThiID
                        where b.UserID == userId
                        orderby b.ThoiGianNop descending
                        select new LichSuThiViewModel
                        {
                            IDBaiThi = b.ID,
                            TenDe = d.TenDe,
                            NgayLam = b.ThoiGianBatDau ?? DateTime.Now,
                            Diem = (double)(b.Diem ?? 0),
                            ThoiGianLam = b.ThoiGianLam ?? 0
                        }).ToList();

            return View(data);
        }



    }
}