using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Nhom28_WebsiteThiTracNghiem.Models
{
    public class HoSoViewModel
    {
        public int ID { get; set; }
        public string TenDangNhap { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
        public string VaiTro { get; set; }
    }
    public class EditProfileViewModel
    {
        public int ID { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
    }
    public class ChangePasswordViewModel
    {
        public int ID { get; set; }
        public string OldPassword { get; set; }
        public string NewPassword { get; set; }
        public string ConfirmPassword { get; set; }
    }
    public class LichSuThiViewModel
    {
        public int IDBaiThi { get; set; }
        public string TenDe { get; set; }
        public DateTime NgayLam { get; set; }
        public double Diem { get; set; }
        public int ThoiGianLam { get; set; }
    }

}