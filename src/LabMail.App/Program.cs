using System.Windows.Forms;

namespace LabMail.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Không để exception chưa bắt làm ứng dụng thoát đột ngột.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        ApplicationConfiguration.Initialize();
        Application.ThreadException += (_, e) => ShowFatal(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowFatal(e.ExceptionObject as Exception);
        Application.Run(new LauncherForm());
    }

    private static void ShowFatal(Exception? ex) =>
        MessageBox.Show("Đã xảy ra lỗi không mong muốn:\n" + (ex?.Message ?? "không rõ"), "Lỗi",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
}
