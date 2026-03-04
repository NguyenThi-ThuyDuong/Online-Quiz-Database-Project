using System.Web;
using System.Web.Mvc;

namespace Nhom28_WebsiteThiTracNghiem
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
        }
    }
}
