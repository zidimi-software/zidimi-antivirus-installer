using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;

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
/// One language in the list of the combobox. Every language writes its own name in its own
/// language, so that everyone finds their language in the list.
/// </summary>
public sealed class InstallerLanguageOption
{
    /// <summary>Creates the entry of one language.</summary>
    /// <param name="language">The language behind the entry.</param>
    /// <param name="displayName">The name of the language in that language.</param>
    public InstallerLanguageOption(InstallerLanguage language, string displayName)
    {
        Language = language;
        DisplayName = displayName;
    }

    /// <summary>The language behind the entry.</summary>
    public InstallerLanguage Language { get; }

    /// <summary>The name of the language, written in that language.</summary>
    public string DisplayName { get; }

    /// <summary>The name of the language, so the combobox shows it.</summary>
    public override string ToString() => DisplayName;
}

/// <summary>
/// Every sentence of the wizard, in the languages of the suite. The wizard starts in English
/// and the person picks another language in the combobox of the sidebar.
///
/// A new language is added in two places: a value in <see cref="InstallerLanguage"/> and one
/// block of words in <see cref="Words"/>. Nothing else has to change.
/// </summary>
public static class InstallerStrings
{
    /// <summary>The language the wizard starts in.</summary>
    public const InstallerLanguage DefaultLanguage = InstallerLanguage.English;

    /// <summary>The words of every language, keyed by language and then by the key of the sentence.</summary>
    static readonly Dictionary<InstallerLanguage, Dictionary<string, string>> Words = new()
    {
        [InstallerLanguage.English] = new()
        {
            ["window_title"] = "Setup Zidimi Antivirus",
            ["app_name"] = "Zidimi Antivirus",
            ["app_setup"] = "Setup",
            ["app_version"] = "Version {0}",
            ["nav_welcome"] = "Welcome",
            ["nav_welcome_sub"] = "Start",
            ["nav_options"] = "Options",
            ["nav_check"] = "System check",
            ["nav_check_sub"] = "Readiness",
            ["nav_components"] = "Components",
            ["nav_components_sub"] = "What to install",
            ["nav_remove"] = "Removing",
            ["nav_install"] = "Installing",
            ["nav_install_sub"] = "Progress",
            ["nav_finish"] = "Done",
            ["nav_finish_sub"] = "Result",
            ["welcome_title"] = "Welcome to Zidimi Antivirus",
            ["welcome_body"] = "The setup will install Zidimi Antivirus on your computer in a few minutes. Close other running programs before you continue.",
            ["welcome_terms"] = "I agree to the Terms of Use and the Privacy Policy.",
            ["welcome_terms_prefix"] = "I agree to the ",
            ["welcome_terms_link"] = "Terms of Use",
            ["welcome_terms_and"] = " and the ",
            ["welcome_privacy_link"] = "Privacy Policy",
            ["welcome_terms_suffix"] = ".",
            ["welcome_samples"] = "Anonymously submit suspicious files to improve detection (optional).",
            ["options_title"] = "Installation options",
            ["options_body"] = "Choose where to install and the components you want to use.",
            ["options_components"] = "Components",
            ["welcome_banner"] = "Zidimi Antivirus is made of four Windows services. They keep working in the background, also when no window is open.",
            ["welcome_install"] = "Install now",
            ["welcome_repair"] = "Uninstall Zidimi Antivirus",
            ["welcome_exit"] = "Exit",
            ["welcome_what_title"] = "What is installed",
            ["welcome_what_body"] = "Every service can be switched off later in the settings of the program.",
            ["welcome_admin_needed"] = "The wizard asks for administrator rights when it changes the computer.",
            ["check_title"] = "Check this computer",
            ["check_body"] = "The wizard looks at the things that the installation needs. Nothing is changed here.",
            ["check_windows"] = "Windows version",
            ["check_admin"] = "Administrator rights",
            ["check_runtime"] = "Runtime",
            ["check_disk"] = "Free disk space",
            ["check_installed"] = "Existing installation",
            ["check_data"] = "Data folder",
            ["check_package"] = "Program files",
            ["check_package_body"] = "The package with the program files of the suite is next to the wizard. It is unpacked into the install folder when the installation starts.",
            ["check_package_flat"] = "The program files are next to the wizard.",
            ["check_package_missing"] = "The package with the program files was not found next to the wizard.",
            ["check_windows_ok"] = "Windows 10 or newer is needed for the services and the shield.",
            ["check_windows_fail"] = "This version of Windows is too old for the services.",
            ["check_admin_value_admin"] = "Administrator",
            ["check_admin_value_user"] = "Standard user",
            ["check_runtime_body"] = "The program needs the .NET 8 runtime, the desktop version.",
            ["check_disk_body"] = "The services, the signatures and the quarantine need some room on the disk.",
            ["value_unknown"] = "unknown",
            ["check_installed_none"] = "Zidimi Antivirus is not installed on this computer yet.",
            ["check_installed_existing"] = "The existing services are replaced by the new ones.",
            ["check_data_exists"] = "The folder exists and the settings are kept in it.",
            ["check_data_missing"] = "The folder is created when the installation starts.",
            ["check_data_unreadable"] = "The folder cannot be read right now.",
            ["value_not_found"] = "not found",
            ["check_pass"] = "Ready",
            ["check_warning"] = "Warning",
            ["check_fail"] = "Failed",
            ["check_admin_warning"] = "The services can only be registered with administrator rights.",
            ["check_elevate"] = "Restart as administrator",
            ["check_elevate_hint"] = "Windows asks for permission and the wizard starts again with the rights it needs.",
            ["components_title"] = "Choose the components",
            ["components_body"] = "The services that are switched off here are not installed.",
            ["components_services"] = "Protection services",
            ["components_integration"] = "Windows integration",
            ["components_shell"] = "Windows shell extension",
            ["components_shell_body"] = "Lets the product scan a file before it is opened when the setting is switched on.",
            ["components_menu"] = "Right-click menu of Explorer",
            ["components_menu_body"] = "Adds the Zidimi entry to every file and folder of Explorer.",
            ["components_start"] = "Start the services with Windows",
            ["components_start_body"] = "The protection is active before you sign in.",
            ["components_folder"] = "Install folder",
            ["install_title"] = "Installing…",
            ["install_body"] = "Please do not turn off the computer during setup.",
            ["install_progress"] = "Overall progress",
            ["install_stage"] = "Step: {0}",
            ["install_log"] = "Log",
            ["install_cancel"] = "Cancel",
            ["install_waiting"] = "Waiting...",
            ["finish_installed_title"] = "Setup complete",
            ["finish_installed_body"] = "Zidimi Antivirus is ready to protect your computer.",
            ["finish_restart_hint"] = "Restart the computer to activate the protection driver.",
            ["finish_failed_title"] = "The installation did not finish",
            ["finish_failed_body"] = "Read the log below to see what went wrong. You can run the wizard again.",
            ["finish_removed_title"] = "Zidimi Antivirus was removed",
            ["finish_removed_body"] = "The services, the right-click menu and the program files are gone. The shared settings are kept.",
            ["finish_launch"] = "Open Zidimi Antivirus",
            ["finish_folder"] = "Open the folder",
            ["finish_close"] = "Finish",
            ["finish_services"] = "Services",
            ["mode_install"] = "Install",
            ["mode_uninstall"] = "Remove",
            ["mode_uninstall_title"] = "Remove Zidimi Antivirus",
            ["mode_uninstall_body"] = "Every service, the right-click menu of Explorer, the shell extension and the program files are removed. The shared settings are kept.",
            ["mode_uninstall_confirm"] = "Remove everything",
            ["status_installed"] = "Installed",
            ["status_not_installed"] = "Not installed",
            ["status_running"] = "Running",
            ["status_stopped"] = "Stopped",
            ["theme_light"] = "Light",
            ["theme_dark"] = "Dark",
            ["theme_system"] = "System",
            ["language_label"] = "Language",
            ["common_back"] = "Back",
            ["common_next"] = "Next",
            ["common_install"] = "Install",
            ["common_cancel"] = "Cancel",
            ["common_working"] = "Working...",
        },

        [InstallerLanguage.Vietnamese] = new()
        {
            ["window_title"] = "Cài đặt Zidimi Antivirus",
            ["app_name"] = "Zidimi Antivirus",
            ["app_setup"] = "Trình cài đặt",
            ["app_version"] = "Phiên bản {0}",
            ["nav_welcome"] = "Chào mừng",
            ["nav_welcome_sub"] = "Bắt đầu",
            ["nav_options"] = "Tùy chọn",
            ["nav_check"] = "Kiểm tra hệ thống",
            ["nav_check_sub"] = "Sẵn sàng",
            ["nav_components"] = "Thành phần",
            ["nav_components_sub"] = "Cài đặt gì",
            ["nav_remove"] = "Đang gỡ bỏ",
            ["nav_install"] = "Cài đặt",
            ["nav_install_sub"] = "Tiến trình",
            ["nav_finish"] = "Hoàn tất",
            ["nav_finish_sub"] = "Kết quả",
            ["welcome_title"] = "Chào mừng đến với Zidimi Antivirus",
            ["welcome_body"] = "Trình cài đặt sẽ đưa Zidimi Antivirus vào máy bạn trong vài phút. Hãy đóng các chương trình đang chạy trước khi tiếp tục.",
            ["welcome_terms"] = "Tôi đồng ý với Điều khoản sử dụng và Chính sách quyền riêng tư.",
            ["welcome_terms_prefix"] = "Tôi đồng ý với ",
            ["welcome_terms_link"] = "Điều khoản sử dụng",
            ["welcome_terms_and"] = " và ",
            ["welcome_privacy_link"] = "Chính sách quyền riêng tư",
            ["welcome_terms_suffix"] = ".",
            ["welcome_samples"] = "Gửi ẩn danh các tệp đáng ngờ để cải thiện khả năng phát hiện (không bắt buộc).",
            ["options_title"] = "Tùy chọn cài đặt",
            ["options_body"] = "Chọn nơi cài đặt và các thành phần bạn muốn dùng.",
            ["options_components"] = "Thành phần",
            ["welcome_banner"] = "Zidimi Antivirus gồm bốn dịch vụ Windows. Chúng vẫn hoạt động ở nền, ngay cả khi không có cửa sổ nào mở.",
            ["welcome_install"] = "Cài đặt ngay",
            ["welcome_repair"] = "Gỡ cài đặt Zidimi Antivirus",
            ["welcome_exit"] = "Thoát",
            ["welcome_what_title"] = "Những gì được cài đặt",
            ["welcome_what_body"] = "Mỗi dịch vụ đều có thể tắt sau trong phần cài đặt của chương trình.",
            ["welcome_admin_needed"] = "Trình cài đặt sẽ yêu cầu quyền quản trị khi thay đổi máy tính.",
            ["check_title"] = "Kiểm tra máy tính này",
            ["check_body"] = "Trình cài đặt xem các thứ mà việc cài đặt cần. Ở bước này không có gì bị thay đổi.",
            ["check_windows"] = "Phiên bản Windows",
            ["check_admin"] = "Quyền quản trị",
            ["check_runtime"] = "Môi trường chạy",
            ["check_disk"] = "Dung lượng đĩa trống",
            ["check_installed"] = "Bản cài đặt hiện có",
            ["check_data"] = "Thư mục dữ liệu",
            ["check_package"] = "Tệp chương trình",
            ["check_package_body"] = "Gói chứa tệp chương trình của bộ sản phẩm nằm cạnh trình hướng dẫn. Gói được giải nén vào thư mục cài đặt khi bắt đầu cài.",
            ["check_package_flat"] = "Các tệp chương trình nằm cạnh trình hướng dẫn.",
            ["check_package_missing"] = "Không tìm thấy gói chứa tệp chương trình cạnh trình hướng dẫn.",
            ["check_windows_ok"] = "Cần Windows 10 hoặc mới hơn để các dịch vụ và lớp bảo vệ hoạt động.",
            ["check_windows_fail"] = "Phiên bản Windows này quá cũ để chạy các dịch vụ.",
            ["check_admin_value_admin"] = "Quản trị viên",
            ["check_admin_value_user"] = "Người dùng tiêu chuẩn",
            ["check_runtime_body"] = "Chương trình cần môi trường chạy .NET 8 dành cho máy tính.",
            ["check_disk_body"] = "Các dịch vụ, chữ ký số và kho cách ly cần một ít dung lượng trên đĩa.",
            ["value_unknown"] = "không rõ",
            ["check_installed_none"] = "Zidimi Antivirus chưa được cài trên máy tính này.",
            ["check_installed_existing"] = "Các dịch vụ đang có sẽ được thay bằng bản mới.",
            ["check_data_exists"] = "Thư mục đã tồn tại và cài đặt được giữ trong đó.",
            ["check_data_missing"] = "Thư mục sẽ được tạo khi bắt đầu cài đặt.",
            ["check_data_unreadable"] = "Hiện không thể đọc thư mục.",
            ["value_not_found"] = "không tìm thấy",
            ["check_pass"] = "Sẵn sàng",
            ["check_warning"] = "Cảnh báo",
            ["check_fail"] = "Lỗi",
            ["check_admin_warning"] = "Các dịch vụ chỉ có thể đăng ký khi có quyền quản trị.",
            ["check_elevate"] = "Chạy lại với quyền quản trị",
            ["check_elevate_hint"] = "Windows sẽ hỏi quyền và trình cài đặt chạy lại với quyền cần thiết.",
            ["components_title"] = "Chọn các thành phần",
            ["components_body"] = "Các dịch vụ không được chọn ở đây sẽ không được cài đặt.",
            ["components_services"] = "Dịch vụ bảo vệ",
            ["components_integration"] = "Tích hợp với Windows",
            ["components_shell"] = "Tiện ích mở rộng của Windows",
            ["components_shell_body"] = "Cho phép sản phẩm quét tệp trước khi mở khi cài đặt tương ứng được bật.",
            ["components_menu"] = "Menu chuột phải của Explorer",
            ["components_menu_body"] = "Thêm mục Zidimi vào mọi tệp và thư mục của Explorer.",
            ["components_start"] = "Khởi động dịch vụ cùng Windows",
            ["components_start_body"] = "Tính năng bảo vệ hoạt động trước khi bạn đăng nhập.",
            ["components_folder"] = "Thư mục cài đặt",
            ["install_title"] = "Đang cài đặt…",
            ["install_body"] = "Vui lòng không tắt máy trong lúc cài đặt.",
            ["install_progress"] = "Tổng tiến độ",
            ["install_stage"] = "Bước: {0}",
            ["install_log"] = "Nhật ký",
            ["install_cancel"] = "Huỷ",
            ["install_waiting"] = "Đang chờ...",
            ["finish_installed_title"] = "Cài đặt hoàn tất",
            ["finish_installed_body"] = "Zidimi Antivirus đã sẵn sàng bảo vệ máy của bạn.",
            ["finish_restart_hint"] = "Cần khởi động lại máy để kích hoạt trình điều khiển bảo vệ.",
            ["finish_failed_title"] = "Việc cài đặt chưa hoàn tất",
            ["finish_failed_body"] = "Đọc nhật ký bên dưới để biết điều gì đã hỏng. Bạn có thể chạy lại trình cài đặt.",
            ["finish_removed_title"] = "Zidimi Antivirus đã được gỡ bỏ",
            ["finish_removed_body"] = "Các dịch vụ, menu chuột phải và tệp chương trình đã được gỡ. Cài đặt dùng chung vẫn được giữ.",
            ["finish_launch"] = "Mở Zidimi Antivirus",
            ["finish_folder"] = "Mở thư mục",
            ["finish_close"] = "Hoàn tất",
            ["finish_services"] = "Dịch vụ",
            ["mode_install"] = "Cài đặt",
            ["mode_uninstall"] = "Gỡ bỏ",
            ["mode_uninstall_title"] = "Gỡ Zidimi Antivirus",
            ["mode_uninstall_body"] = "Mọi dịch vụ, menu chuột phải của Explorer, tiện ích mở rộng và tệp chương trình đều bị gỡ. Cài đặt dùng chung vẫn được giữ.",
            ["mode_uninstall_confirm"] = "Gỡ tất cả",
            ["status_installed"] = "Đã cài",
            ["status_not_installed"] = "Chưa cài",
            ["status_running"] = "Đang chạy",
            ["status_stopped"] = "Đã dừng",
            ["theme_light"] = "Sáng",
            ["theme_dark"] = "Tối",
            ["theme_system"] = "Hệ thống",
            ["language_label"] = "Ngôn ngữ",
            ["common_back"] = "Quay lại",
            ["common_next"] = "Tiếp tục",
            ["common_install"] = "Cài đặt",
            ["common_cancel"] = "Huỷ",
            ["common_working"] = "Đang xử lý...",
        },
    };

    /// <summary>
    /// The languages of the combobox, in the order they are shown. The name of every language
    /// is written in that language itself.
    /// </summary>
    public static IReadOnlyList<InstallerLanguageOption> AvailableLanguages { get; } =
        new ReadOnlyCollection<InstallerLanguageOption>(new List<InstallerLanguageOption>
        {
            new(InstallerLanguage.English, "English"),
            new(InstallerLanguage.Vietnamese, "Tiếng Việt")
        });

    /// <summary>The language that is used now.</summary>
    public static InstallerLanguage Language { get; private set; } = DefaultLanguage;

    /// <summary>Raised after the language was changed.</summary>
    public static event EventHandler? LanguageChanged;

    /// <summary>Switches the language and tells the window to paint itself again.</summary>
    public static void SetLanguage(InstallerLanguage language)
    {
        if (Language == language) return;
        if (!Words.ContainsKey(language)) return;

        Language = language;
        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>The sentence behind a key.</summary>
    public static string T(string key)
    {
        if (Words.TryGetValue(Language, out Dictionary<string, string>? pack)
            && pack.TryGetValue(key, out string? text))
        {
            return text;
        }

        // A word that is missing in the chosen language falls back to English.
        if (Words.TryGetValue(DefaultLanguage, out Dictionary<string, string>? fallback)
            && fallback.TryGetValue(key, out string? english))
        {
            return english;
        }

        return key;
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
