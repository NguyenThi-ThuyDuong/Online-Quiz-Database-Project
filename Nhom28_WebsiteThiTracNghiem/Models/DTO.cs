using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Nhom28_WebsiteThiTracNghiem.Models
{
    public class KetQuaSinhVienDTO
    {
        public int BaiLamID { get; set; }
        public string UserID { get; set; }
        public string HoTen { get; set; }

        public string DeThiID { get; set; }
        public string TenDe { get; set; }

        public string LopID { get; set; }
        public string TenLop { get; set; }

        public decimal? Diem { get; set; }
        public DateTime? ThoiGianNop { get; set; }
    }
    // DTO hiển thị danh sách lớp kèm tên GV và Môn
    public class LopHocDTO
    {
        public string LopID { get; set; }
        public string TenLop { get; set; }
        public string TenMonHoc { get; set; }
        public string TenGiaoVien { get; set; }
        public string NienKhoa { get; set; }
    }

    // DTO hứng dữ liệu từ SP_LayBaiLamTheoLop

    public class BaiLamDTO
    {
        public string BaiLamID { get; set; }

        public string UserID { get; set; }

        public string HoTen { get; set; }

        public string DeThiID { get; set; }
        public decimal? Diem { get; set; }

        public DateTime? ThoiGianNop { get; set; }
    }

    // DTO hiển thị danh sách đề thi
    public class DeThiDTO
    {
        public string DeThiID { get; set; }
        public string TenDe { get; set; }
        public string TenMonHoc { get; set; } // Lấy từ bảng MONHOC
        public string NguoiTao { get; set; }  // Lấy HoTen từ bảng NGUOIDUNG
        public int? ThoiGian { get; set; }    // Thời gian làm bài (phút)
        public int? TongSoCau { get; set; }
        public DateTime? NgayTao { get; set; }
    }

    public class BaoCaoDTO
    {
        // 1. Thống kê số lượng tổng quan
        public int TongSoHocSinh { get; set; }
        public int TongSoDeThi { get; set; }
        public int TongSoBaiLam { get; set; }

        public int[] PhoDiem { get; set; }

        // 3. Danh sách Top học sinh điểm cao
        public List<BaiLamDTO> TopHocSinh { get; set; }
    }

    public class LichThiDTO
    {
        public int ID { get; set; }

        public string LichThiID { get; set; }

        public string DeThiID { get; set; }
        public string TenDe { get; set; }

        public string LopID { get; set; }
        public string TenLop { get; set; }

        public DateTime? NgayThi { get; set; }

        // 3. Kiểu giờ trong SQL là time(7) -> C# là TimeSpan
        public TimeSpan? GioBatDau { get; set; }
        public TimeSpan? GioKetThuc { get; set; }

        public string HinhThuc { get; set; }

        public string TrangThai { get; set; }
    }
}