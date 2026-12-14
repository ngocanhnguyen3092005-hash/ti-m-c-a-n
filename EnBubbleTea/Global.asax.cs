using System.Data.Entity;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;
using System.Web.Routing;
using EnBubbleTea.Data;

namespace EnBubbleTea
{
    public class RotApplication : HttpApplication
    {
        protected void Application_Error()
        {
            if (!(Server.GetLastError()?.GetBaseException() is LocalTeaDatabaseUnavailableException))
                return;

            Server.ClearError();
            Response.Clear();
            Response.StatusCode = 503;
            Response.TrySkipIisCustomErrors = true;
            Response.ContentType = "text/plain; charset=utf-8";
            Response.Write("Én Bubble Tea chưa mở được cơ sở dữ liệu 2311556255. " +
                "Kiểm tra SQL Server Express hoặc LocalDB đang chạy và tài khoản Windows có quyền sử dụng database. " +
                "Mở tệp Database/Setup_2311556255.sql trong SSMS và chạy để cài đặt cơ sở dữ liệu.");
        }

        protected void Application_Start()
        {
            MvcHandler.DisableMvcResponseHeader = true;
            AntiForgeryConfig.CookieName = "EnBubbleTeaToken";
            Database.SetInitializer<RotContext>(null);

            RouteConfig.RegisterRoutes(RouteTable.Routes);
        }
    }
}
