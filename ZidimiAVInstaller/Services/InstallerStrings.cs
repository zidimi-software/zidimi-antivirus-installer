using System;
using System.Collections.Generic;
using System.Globalization;

namespace ZidimiAVInstaller.Services;

/// <summary>The languages the wizard speaks.</summary>
public enum InstallerLanguage
{
    /// <summary>English.</summary>
    English,
    /// <summary>Vietnamese.</summary>
    Vietnamese
}

/// <summary>
/// Every sentence of the wizard, in the two languages of the suite. The wizard starts in the
/// language of Windows and the person can switch it in the sidebar.
/// </summary>
public static class InstallerStrings
{
    static readonly Dictionary<string, (string En, string Vi)> Table = new()
    {
        ["app_name"] = ("Zidimi Antivirus", "Zidimi Antivirus"),
        ["app_setup"] = ("Setup", "Trình cài đặt"),
        ["app_version"] = ("Version {0}", "Phiên bản {0}"),

        ["nav_welcome"] = ("Welcome", "Chào mừng"),
        ["nav_welcome_sub"] = ("Start", "Bắt đầu"),
        ["nav_check"] = ("System check", "Kiểm tra hệ thống"),
        ["nav_check_sub"] = ("Readiness", "Sẵn sàng"),
        ["nav_components"] = ("Components", "Thành phần"),
        ["nav_components_sub"] = ("What to install", "Cài đặt gì"),
        ["nav_install"] = ("Installing", "Đang cài đặt"),
        ["nav_install_sub"] = ("Progress", "Tiến trình"),
        ["nav_finish"] = ("Finished", "Hoàn tất"),
        ["nav_finish_sub"] = ("Result", "Kết quả"),

        ["welcome_title"] = ("Install Zidimi Antivirus", "Cài đặt Zidimi Antivirus"),
        ["welcome_body"] = ("Four Windows services do the real work in the background. The wizard registers them, prepares the shared data folder and puts the right-click menu of Explorer in place.",
                            "Bốn dịch vụ Windows làm việc thật sự ở nền. Trình cài đặt đăng ký chúng, chuẩn bị thư mục dữ liệu dùng chung và cài menu chuột phải cho Explorer."),
        ["welcome_banner"] = ("Zidimi Antivirus is made of four Windows services. They keep working in the background, also when no window is open.",
                              "Zidimi Antivirus gồm bốn dịch vụ Windows. Chúng vẫn hoạt động ở nền, ngay cả khi không có cửa sổ nào mở."),
        ["welcome_install"] = ("Install now", "Cài đặt ngay"),
        ["welcome_repair"] = ("Repair or uninstall", "Sửa chữa hoặc gỡ cài đặt"),
        ["welcome_exit"] = ("Exit", "Thoát"),
        ["welcome_what_title"] = ("What is installed", "Những gì được cài đặt"),
        ["welcome_what_body"] = ("Every service can be switched off later in the settings of the program.",
                                  "Mỗi dịch vụ đều có thể tắt sau trong phần cài đặt của chương trình."),
        ["welcome_admin_needed"] = ("The wizard asks for administrator rights when it changes the computer.",
                                     "Trình cài đặt sẽ yêu cầu quyền quản trị khi thay đổi máy tính."),

        ["check_title"] = ("Check this computer", "Kiểm tra máy tính này"),
        ["check_body"] = ("The wizard looks at the things that the installation needs. Nothing is changed here.",
                          "Trình cài đặt xem các thứ mà việc cài đặt cần. Ở bước này không có gì bị thay đổi."),
        ["check_windows"] = ("Windows version", "Phiên bản Windows"),
        ["check_admin"] = ("Administrator rights", "Quyền quản trị"),
        ["check_runtime"] = ("Runtime", "Môi trường chạy"),
        ["check_disk"] = ("Free disk space", "Dung lượng đĩa trống"),
        ["check_installed"] = ("Existing installation", "Bản cài đặt hiện có"),
        ["check_data"] = ("Data folder", "Thư mục dữ liệu"),
        ["check_package"] = ("Program files", "Tệp chương trình"),
        ["check_package_body"] = ("The package with the program files of the suite is next to the wizard. It is unpacked into the install folder when the installation starts.",
                                  "Gói chứa tệp chương trình của bộ sản phẩm nằm cạnh trình hướng dẫn. Gói được giải nén vào thư mục cài đặt khi bắt đầu cài."),
        ["check_package_flat"] = ("The program files are next to the wizard.",
                                  "Các tệp chương trình nằm cạnh trình hướng dẫn."),
        ["check_package_missing"] = ("The package with the program files was not found next to the wizard.",
                                     "Không tìm thấy gói chứa tệp chương trình cạnh trình hướng dẫn."),
        ["check_pass"] = ("Ready", "Sẵn sàng"),
        ["check_warning"] = ("Warning", "Cảnh báo"),
        ["check_fail"] = ("Failed", "Lỗi"),
        ["check_admin_warning"] = ("The services can only be registered with administrator rights.",
                                   "Các dịch vụ chỉ có thể đăng ký khi có quyền quản trị."),
        ["check_elevate"] = ("Restart as administrator", "Chạy lại với quyền quản trị"),
        ["check_elevate_hint"] = ("Windows asks for permission and the wizard starts again with the rights it needs.",
                                   "Windows sẽ hỏi quyền và trình cài đặt chạy lại với quyền cần thiết."),

        ["components_title"] = ("Choose the components", "Chọn các thành phần"),
        ["components_body"] = ("The services that are switched off here can be started later from the program.",
                               "Các dịch vụ không được chọn ở đây vẫn có thể bật sau trong chương trình."),
        ["components_services"] = ("Protection services", "Dịch vụ bảo vệ"),
        ["components_integration"] = ("Windows integration", "Tích hợp với Windows"),
        ["components_shell"] = ("Scan a file when it is opened", "Quét tệp khi mở"),
        ["components_shell_body"] = ("The shell extension asks the protection service to look at the file before it starts.",
                                     "Tiện ích mở rộng nhờ dịch vụ bảo vệ kiểm tra tệp trước khi nó chạy."),
        ["components_menu"] = ("Right-click menu of Explorer", "Menu chuột phải của Explorer"),
        ["components_menu_body"] = ("Adds the Zidimi entry to every file and folder of Explorer.",
                                    "Thêm mục Zidimi vào mọi tệp và thư mục của Explorer."),
        ["components_start"] = ("Start the services with Windows", "Khởi động dịch vụ cùng Windows"),
        ["components_start_body"] = ("The protection is active before you sign in.",
                                     "Tính năng bảo vệ hoạt động trước khi bạn đăng nhập."),
        ["components_folder"] = ("Install folder", "Thư mục cài đặt"),

        ["install_title"] = ("Installing Zidimi Antivirus", "Đang cài đặt Zidimi Antivirus"),
        ["install_body"] = ("Please wait while the services are registered. The window may ask for permission.",
                            "Vui lòng đợi trong khi các dịch vụ được đăng ký. Cửa sổ có thể hỏi quyền."),
        ["install_stage"] = ("Step: {0}", "Bước: {0}"),
        ["install_log"] = ("Log", "Nhật ký"),
        ["install_cancel"] = ("Cancel", "Huỷ"),
        ["install_waiting"] = ("Waiting...", "Đang chờ..."),

        ["finish_installed_title"] = ("Zidimi Antivirus is installed", "Zidimi Antivirus đã được cài đặt"),
        ["finish_installed_body"] = ("The services are registered and run in the background.",
                                    "Các dịch vụ đã được đăng ký và chạy ở nền."),
        ["finish_failed_title"] = ("The installation did not finish", "Việc cài đặt chưa hoàn tất"),
        ["finish_failed_body"] = ("Read the log below to see what went wrong. You can run the wizard again.",
                                  "Đọc nhật ký bên dưới để biết điều gì đã hỏng. Bạn có thể chạy lại trình cài đặt."),
        ["finish_removed_title"] = ("Zidimi Antivirus was removed", "Zidimi Antivirus đã được gỡ bỏ"),
        ["finish_removed_body"] = ("The services and the right-click menu are gone. The program files stay where they are.",
                                    "Các dịch vụ và menu chuột phải đã được gỡ. Tệp chương trình vẫn còn ở vị trí cũ."),
        ["finish_launch"] = ("Open Zidimi Antivirus", "Mở Zidimi Antivirus"),
        ["finish_folder"] = ("Open the folder", "Mở thư mục"),
        ["finish_close"] = ("Close", "Đóng"),
        ["finish_services"] = ("Services", "Dịch vụ"),

        ["mode_install"] = ("Install", "Cài đặt"),
        ["mode_uninstall"] = ("Remove", "Gỡ bỏ"),
        ["mode_uninstall_title"] = ("Remove Zidimi Antivirus", "Gỡ Zidimi Antivirus"),
        ["mode_uninstall_body"] = ("Every service, the right-click menu of Explorer and the shell extension are removed. The program files stay where they are.",
                                   "Mọi dịch vụ, menu chuột phải của Explorer và tiện ích mở rộng đều bị gỡ. Tệp chương trình vẫn còn ở vị trí cũ."),
        ["mode_uninstall_confirm"] = ("Remove everything", "Gỡ tất cả"),

        ["status_installed"] = ("Installed", "Đã cài"),
        ["status_not_installed"] = ("Not installed", "Chưa cài"),
        ["status_running"] = ("Running", "Đang chạy"),
        ["status_stopped"] = ("Stopped", "Đã dừng"),

        ["theme_light"] = ("Light", "Sáng"),
        ["theme_dark"] = ("Dark", "Tối"),
        ["theme_system"] = ("System", "Hệ thống"),

        ["common_back"] = ("Back", "Quay lại"),
        ["common_next"] = ("Next", "Tiếp tục"),
        ["common_install"] = ("Install", "Cài đặt"),
        ["common_cancel"] = ("Cancel", "Huỷ"),
        ["common_working"] = ("Working...", "Đang xử lý...")
    };

    /// <summary>The language that is used now.</summary>
    public static InstallerLanguage Language { get; private set; } = InstallerLanguage.English;

    /// <summary>Raised after the language was changed.</summary>
    public static event EventHandler? LanguageChanged;

    /// <summary>The language of Windows, English when it is not Vietnamese.</summary>
    public static InstallerLanguage SystemLanguage()
    {
        try
        {
            string name = System.Globalization.CultureInfo.CurrentUICulture.Name;
            if (name.StartsWith("vi", StringComparison.OrdinalIgnoreCase)) return InstallerLanguage.Vietnamese;
        }
        catch
        {
            // A culture that cannot be read keeps English.
        }

        return InstallerLanguage.English;
    }

    /// <summary>Switches the language and tells the window to paint itself again.</summary>
    public static void SetLanguage(InstallerLanguage language)
    {
        if (Language == language) return;
        Language = language;
        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>The sentence behind a key.</summary>
    public static string T(string key)
    {
        if (!Table.TryGetValue(key, out (string En, string Vi) entry))
            return key;

        return Language == InstallerLanguage.Vietnamese ? entry.Vi : entry.En;
    }

    /// <summary>A sentence with the values filled in.</summary>
    public static string T(string key, params object[] args)
    {
        string template = T(key);
        try
        {
            return string.Format(CultureInfo.CurrentCulture, template, args);
        }
        catch (FormatException)
        {
            return template;
        }
    }
}
