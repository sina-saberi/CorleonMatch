using CorleonMatch.Agent.Artifacts;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using System.ComponentModel;

namespace CorleonMatch.Agent.Localization;

/// <summary>Provides localized Agent UI text.</summary>
public sealed class AgentLocalization : INotifyPropertyChanged
{
    public static AgentLocalization Instance { get; } = new();
    private static readonly string PreferencePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorleonMatch", "language.txt");
    private static readonly Dictionary<string, (string Key, string Persian)> Strings = new()
    {
        ["Administrator permission was not granted. Start the Agent again to approve the Windows prompt."] = ("LocElevationCancelled", "مجوز مدیر سیستم تأیید نشد. ایجنت را دوباره اجرا کنید و درخواست ویندوز را تأیید کنید."),
        ["The Agent could not request administrator permission. Start CorleonMatch.Agent.exe as administrator."] = ("LocElevationFailed", "درخواست مجوز مدیر سیستم امکان‌پذیر نبود. فایل CorleonMatch.Agent.exe را با دسترسی مدیر سیستم اجرا کنید."),
        ["Tournament server address"] = ("LocBackendAddress", "نشانی سرور مسابقات"),
        ["Connect the Agent to your CorleonMatch website. Use HTTPS for a remote server."] = ("LocBackendHint", "ایجنت را به وب‌سایت کورلئون‌مچ متصل کنید. برای سرور راه دور از HTTPS استفاده کنید."),
        ["Server URL"] = ("LocBackendUrl", "نشانی سرور"),
        ["Running Docker on this PC? Use this address with the default Web port."] = ("LocBackendLocalHint", "اگر داکر روی همین رایانه اجرا می‌شود، از این نشانی با پورت پیش‌فرض وب استفاده کنید."),
        ["Enter a valid server address."] = ("LocBackendInvalid", "نشانی معتبر سرور را وارد کنید."),
        ["The server address could not be saved."] = ("LocBackendSaveFailed", "ذخیره نشانی سرور امکان‌پذیر نبود."),
        ["Continue"] = ("LocBackendContinue", "ادامه"),
        ["Agent update available"] = ("LocAgentUpdateTitle", "نسخه جدید ایجنت در دسترس است"),
        ["Download and apply Agent version {0}? The Agent will restart."] = ("LocAgentUpdatePrompt", "نسخه {0} ایجنت دانلود و اعمال شود؟ ایجنت دوباره راه‌اندازی خواهد شد."),
        ["The Agent update failed. You can try again later."] = ("LocAgentUpdateFailure", "به‌روزرسانی ایجنت ناموفق بود. بعداً دوباره تلاش کنید."),
        ["No saved captures"] = ("LocTelemetry0", "هیچ ضبطی ذخیره نشده"),
        ["Waiting for map completion"] = ("LocTelemetry1", "در انتظار پایان نقشه"),
        ["No queued files"] = ("LocTelemetry2", "فایلی در صف نیست"),
        ["Checking captures"] = ("LocTelemetry3", "بررسی ضبط‌ها"),
        ["Reading local storage"] = ("LocTelemetry4", "خواندن فضای محلی"),
        ["files"] = ("LocTelemetry5", "فایل"),
        ["Storage unavailable"] = ("LocTelemetry6", "فضای ذخیره‌سازی در دسترس نیست"),
        ["Check storage settings"] = ("LocTelemetry7", "تنظیمات ذخیره‌سازی را بررسی کنید"),
        ["No tournament run"] = ("LocTelemetry8", "تورنمنت اجرا نشده"),
        ["Capture needs attention"] = ("LocTelemetry9", "ضبط نیاز به بررسی دارد"),
        ["Saved file missing or changed"] = ("LocTelemetry10", "فایل ذخیره‌شده گم یا تغییر کرده"),
        ["Saved locally"] = ("LocTelemetry11", "ذخیره‌شده در دستگاه"),
        ["Cache unavailable"] = ("LocTelemetry12", "داده محلی در دسترس نیست"),
        ["Cannot read saved captures"] = ("LocTelemetry13", "خواندن ضبط‌ها ممکن نیست"),
        ["Uploading"] = ("LocTelemetry14", "در حال بارگذاری"),
        ["Confirming upload"] = ("LocTelemetry15", "در انتظار تأیید بارگذاری"),
        ["Upload deferred"] = ("LocTelemetry16", "بارگذاری به تعویق افتاد"),
        [DemoUploadQueue.MissingRunState] = ("LocMissingTournamentRun", "اجرای تورنمنت در سرور پیدا نشد"),
        ["Uploads confirmed"] = ("LocTelemetry17", "بارگذاری‌ها تأیید شد"),
        ["Checking uploads"] = ("LocTelemetry18", "بررسی بارگذاری‌ها"),
        ["files confirmed"] = ("LocTelemetry19", "فایل تأییدشده"),
        ["Upload status unavailable"] = ("LocTelemetry20", "وضعیت بارگذاری در دسترس نیست"),
        ["Awaiting upload check"] = ("LocTelemetry21", "در انتظار بررسی بارگذاری"),
        ["Check local captures"] = ("LocTelemetry22", "ضبط‌های محلی را بررسی کنید"),
        ["Completed maps upload automatically"] = ("LocTelemetry23", "نقشه‌های پایان‌یافته خودکار بارگذاری می‌شوند"),
        ["No active server"] = ("LocTelemetry24", "سرور فعالی وجود ندارد"),
        ["Waiting for server"] = ("LocTelemetry25", "در انتظار سرور"),
        ["Waiting for first sync"] = ("LocTelemetry26", "در انتظار اولین همگام‌سازی"),
        ["free"] = ("LocTelemetry27", "آزاد"),
        ["No map selected"] = ("LocTelemetry28", "نقشه‌ای انتخاب نشده"),
        ["Unassigned"] = ("LocTelemetry29", "تعیین نشده"),
        ["No tournament selected"] = ("LocTelemetry30", "تورنمنتی انتخاب نشده"),
        ["Cached tournament configuration"] = ("LocTelemetry31", "تنظیمات ذخیره‌شده تورنمنت"),
        ["Alive"] = ("LocPlayerAlive", "زنده"),
        ["Dead"] = ("LocPlayerDead", "کشته‌شده"),
        ["Not recorded"] = ("LocPhaseUnknown", "ثبت نشده"),
        ["Warmup must be enabled for every map before starting this tournament."] = ("LocWarmupRequired", "پیش از شروع این تورنمنت، گرم‌کردن باید برای همه نقشه‌ها فعال باشد."),
        ["Start warmup before starting the official match."] = ("LocWarmupFirst", "پیش از شروع بازی رسمی، گرم‌کردن را آغاز کنید."),
        ["Copy connection command"] = ("LocCopyConnect", "کپی دستور اتصال"),
        ["Copied"] = ("LocConnectCopied", "کپی شد"),
        ["Copy failed; refresh and try again"] = ("LocConnectCopyFailed", "کپی ناموفق بود؛ تازه‌سازی و دوباره تلاش کنید"),
        ["Tournament operation failed"] = ("LocTournamentOperationFailed", "عملیات تورنمنت ناموفق بود"),
        ["Dismiss message"] = ("LocDismissOperationError", "بستن پیام"),
        ["The Agent is busy. Wait until the current operation finishes."] = ("LocOperationBusyError", "ایجنت مشغول است. منتظر پایان عملیات فعلی بمانید."),
        ["This operation is unavailable in the Agent's current state."] = ("LocOperationNotReadyError", "این عملیات در وضعیت فعلی ایجنت در دسترس نیست."),
        ["The tournament changed. Refresh before operating."] = ("LocOperationChangedError", "تورنمنت تغییر کرده است. پیش از ادامه، صفحه را تازه کنید."),
        ["This Agent does not own the current run."] = ("LocOperationOwnershipError", "اجرای فعلی در اختیار این ایجنت نیست."),
        ["Another tournament is active. Complete or stop it first."] = ("LocOperationActiveTournamentError", "تورنمنت دیگری فعال است. ابتدا آن را کامل یا متوقف کنید."),
        ["Assign a ready player to each team. All active participants must be ready and assigned."] = ("LocOperationRosterNotReadyError", "به هر تیم دست‌کم یک بازیکن آماده اختصاص دهید. همه شرکت‌کنندگان فعال باید آماده و عضو یک تیم باشند."),
        ["You do not have permission to run this operation."] = ("LocOperationForbiddenError", "اجازه انجام این عملیات را ندارید."),
        ["This tournament or its run is unavailable."] = ("LocOperationUnavailableError", "این تورنمنت یا اجرای آن در دسترس نیست."),
        ["The operation could not reach the server. Check the connection."] = ("LocOperationConnectionError", "ارتباط با سرور برقرار نشد. اتصال را بررسی کنید."),
        ["The operation was not confirmed. Check the run before trying again."] = ("LocOperationUnconfirmedError", "عملیات تأیید نشد. پیش از تلاش دوباره وضعیت اجرا را بررسی کنید."),
        ["The Agent could not read or write a required file. Check host storage."] = ("LocOperationStorageError", "ایجنت نتوانست فایل موردنیاز را بخواند یا بنویسد. فضای ذخیره‌سازی میزبان را بررسی کنید."),
        ["The Agent could not complete the operation."] = ("LocOperationGenericError", "ایجنت نتوانست عملیات را کامل کند."),
        ["In game console:"] = ("LocJoinConsole", "در کنسول بازی:"),
        ["Counter-Strike_Source.exe was not found in the selected installation."] = ("LocClientLauncherMissing", "فایل Counter-Strike_Source.exe در مسیر انتخاب‌شده یافت نشد."),
        ["BOT"] = ("LocBot", "بات"),
        ["Prepared"] = ("LocOperation0", "آماده"),
        ["Starting"] = ("LocOperation1", "در حال راه‌اندازی"),
        ["Restarting"] = ("LocOperation2", "آغاز بازی رسمی"),
        ["Live"] = ("LocOperation4", "بازی رسمی"),
        ["Paused"] = ("LocOperation5", "متوقف"),
        ["MapComplete"] = ("LocOperation6", "پایان نقشه"),
        ["Interrupted"] = ("LocOperation7", "قطع‌شده"),
        ["Stopped"] = ("LocOperation8", "پایان‌یافته"),
        ["Off"] = ("LocOperation10", "خاموش"),
        ["Alpha"] = ("LocOperation11", "آلفا"),
        ["Bravo"] = ("LocOperation12", "براوو"),
        ["Official map capture"] = ("LocOperation13", "ضبط نقشه رسمی"),
        ["No active recording"] = ("LocOperation14", "ضبط فعال نیست"),
        ["Exit Agent"] = ("LocOperation15", "خروج از عامل"),
        ["Stop the active tournament, preserve its recordings, and exit CorleonMatch Agent?"] = ("LocOperation16", "مسابقه فعال متوقف شود، ضبط‌ها حفظ شوند و از عامل خارج شوید؟"),
        ["Recover Server"] = ("LocOperation17", "بازیابی سرور"),
        ["CorleonMatch Agent"] = ("Loc0", "عامل کورلئون‌مچ"),
        ["Match operations utility"] = ("Loc1", "مدیریت عملیات مسابقه"),
        ["Username"] = ("Loc2", "نام کاربری"),
        ["Enter your username"] = ("Loc3", "نام کاربری را وارد کنید"),
        ["Password"] = ("Loc4", "رمز عبور"),
        ["Enter your password"] = ("Loc5", "رمز عبور را وارد کنید"),
        ["Show password"] = ("Loc6", "نمایش رمز عبور"),
        ["Hide password"] = ("Loc7", "پنهان کردن رمز عبور"),
        ["Visible password"] = ("Loc8", "رمز عبور قابل مشاهده"),
        ["Sign in"] = ("Loc9", "ورود"),
        ["Signing in..."] = ("Loc10", "در حال ورود…"),
        ["Disconnected"] = ("Loc11", "قطع اتصال"),
        ["Connecting"] = ("LocRealtime0", "در حال اتصال"),
        ["Synchronizing"] = ("LocRealtime1", "در حال همگام‌سازی"),
        ["Reconnecting"] = ("LocRealtime2", "در حال اتصال دوباره"),
        ["Offline"] = ("LocRealtime3", "آفلاین"),
        ["Settings"] = ("Loc12", "تنظیمات"),
        ["Status"] = ("Loc13", "وضعیت"),
        ["Live logs"] = ("Loc14", "گزارش زنده"),
        ["Live Logs"] = ("Loc15", "گزارش زنده"),
        ["Return to login"] = ("Loc16", "بازگشت به ورود"),
        ["Agent Status"] = ("Loc17", "وضعیت عامل"),
        ["4 total"] = ("Loc18", "۴ تورنمنت"),
        ["Tournaments"] = ("Loc19", "تورنمنت‌ها"),
        ["Sample data"] = ("Loc20", ""),
        ["Recent Activity"] = ("Loc21", "فعالیت اخیر"),
        ["Open Selected Tournament"] = ("Loc22", "باز کردن تورنمنت منتخب"),
        ["Preview mode  |  1 sample tournament running"] = ("Loc23", "حالت آزمایشی | ۱ تورنمنت در حال اجرا"),
        ["Back to tournaments"] = ("Loc24", "بازگشت به تورنمنت‌ها"),
        ["Map: "] = ("Loc25", "نقشه: "),
        ["Phase: "] = ("Loc26", "مرحله: "),
        ["Controls"] = ("Loc27", "کنترل‌ها"),
        ["Preview only: advance to the next phase"] = ("Loc28", "مرحله بعدی"),
        ["Start Warmup"] = ("Loc29", "شروع گرم‌کردن"),
        ["Start Match"] = ("Loc30", "شروع مسابقه"),
        ["Pause"] = ("Loc31", "توقف موقت"),
        ["Resume"] = ("Loc32", "ادامه"),
        ["Match Phases"] = ("Loc33", "مراحل مسابقه"),
        ["Result Cache"] = ("Loc34", "نتایج محلی"),
        ["Sample"] = ("Loc35", "نمونه"),
        ["Not connected"] = ("Loc36", "قطع اتصال"),
        ["Last Sync"] = ("Loc37", "آخرین همگام‌سازی"),
        ["Not synced"] = ("Loc38", "همگام نشده"),
        ["Preview mode"] = ("Loc39", "حالت آزمایشی"),
        ["Uploads"] = ("Loc40", "بارگذاری‌ها"),
        ["1 sample file"] = ("Loc41", "۱ فایل"),
        ["68% (sample)"] = ("Loc42", "۶۸٪"),
        ["Preview mode | Automatic SourceTV"] = ("Loc43", "حالت آزمایشی | ضبط خودکار"),
        ["Agent and game server output"] = ("Loc44", "گزارش عامل و سرور بازی"),
        ["Clear logs"] = ("Loc45", "پاک کردن گزارش"),
        ["Sample output only"] = ("Loc46", ""),
        ["Local Agent preferences"] = ("Loc47", "تنظیمات محلی عامل"),
        ["GENERAL"] = ("Loc48", "عمومی"),
        ["Language"] = ("Loc49", "زبان"),
        ["GAME & STORAGE"] = ("Loc50", "بازی و ذخیره‌سازی"),
        ["Game installation folder"] = ("Loc51", "پوشه نصب بازی"),
        ["Browse folder"] = ("Loc52", "انتخاب پوشه"),
        ["Local data folder"] = ("Loc53", "پوشه داده‌های محلی"),
        ["Save settings"] = ("Loc54", "ذخیره تنظیمات"),
        ["Select folder"] = ("Loc55", "انتخاب پوشه"),
        ["Ready"] = ("Loc56", "آماده"),
        ["Warmup"] = ("Loc57", "گرم‌کردن"),
        ["Running"] = ("Loc58", "در حال اجرا"),
        ["Sync pending"] = ("Loc59", "در انتظار همگام‌سازی"),
        ["Completed"] = ("Loc60", "پایان یافته"),
        ["Halftime switch"] = ("Loc61", "تعویض نیمه"),
        ["Match end"] = ("Loc62", "پایان مسابقه"),
        ["Complete"] = ("Loc63", "انجام شد"),
        ["In progress"] = ("Loc64", "در حال انجام"),
        ["Pending"] = ("Loc65", "در انتظار"),
        ["Server"] = ("Loc66", "سرور"),
        ["Recording"] = ("Loc67", "در حال ضبط"),
        ["Official map"] = ("Loc68", "نقشه رسمی"),
        ["Sync"] = ("Loc69", "همگام‌سازی"),
        ["In sync"] = ("Loc70", "همگام"),
        ["Up to date"] = ("Loc71", "به‌روز"),
        ["Storage"] = ("Loc72", "فضا"),
        ["Online"] = ("Loc73", "متصل"),
        ["35 ms"] = ("Loc74", "۳۵ میلی‌ثانیه"),
        ["412 GB free"] = ("Loc75", "۴۱۲ گیگ آزاد"),
        ["72% free"] = ("Loc76", "۷۲٪ آزاد"),
        ["Player Alpha_jk joined the server"] = ("Loc77", "بازیکن Alpha_jk وارد سرور شد"),
        ["Warmup started (Inferno)"] = ("Loc78", "گرم‌کردن آغاز شد (Inferno)"),
        ["Official match started"] = ("Loc79", "مسابقه رسمی آغاز شد"),
        ["Halftime - side switch"] = ("Loc80", "نیمه مسابقه - تعویض تیم"),
        ["Demo upload in progress (68%)"] = ("Loc81", "بارگذاری دمو (۶۸٪)"),
        ["Preview mode - not authenticated"] = ("Loc82", "حالت آزمایشی - بدون ورود"),
        ["Enter your username and password."] = ("Loc83", "نام کاربری و رمز عبور را وارد کنید."),
        ["Cannot complete sign-in. Check the server connection."] = ("Loc84", "ورود انجام نشد. اتصال سرور را بررسی کنید."),
        ["The server took too long to respond."] = ("Loc85", "زمان پاسخ سرور به پایان رسید."),
        ["Unexpected response from the server."] = ("Loc86", "پاسخ غیرمنتظره سرور."),
        ["Invalid username or password."] = ("Loc87", "نام کاربری یا رمز عبور نادرست است."),
        ["Unable to verify the signed-in session."] = ("Loc88", "تأیید نشست ورود ممکن نیست."),
        ["Select a valid Counter-Strike: Source server installation."] = ("Loc90", "پوشه نصب معتبر سرور کانتر استرایک سورس را انتخاب کنید."),
        ["Installation verified"] = ("Loc91", "پوشه نصب تأیید شد"),
        ["Detect automatically"] = ("Loc92", "جستجوی خودکار"),
        ["Unable to save installation path. Check local permissions."] = ("Loc93", "ذخیره مسیر نصب ممکن نیست. دسترسی‌ها را بررسی کنید."),
        ["Could not complete installation search. Select the game folder manually."] = ("Loc94", "جستجوی پوشه نصب انجام نشد. پوشه بازی را دستی انتخاب کنید."),
        ["LIVE"] = ("Loc96", "زنده"),
        ["Unable to save local settings. Check local permissions."] = ("Loc97", "ذخیره تنظیمات محلی ممکن نیست. دسترسی‌ها را بررسی کنید."),
        ["Select a valid absolute data folder."] = ("Loc98", "مسیر کامل و معتبر پوشه داده‌ها را انتخاب کنید."),
        ["Select a data folder outside the game installation."] = ("Loc99", "پوشه داده‌ها را خارج از محل نصب بازی انتخاب کنید."),
        ["The data folder has no free disk space."] = ("Loc100", "فضای خالی پوشه داده‌ها کافی نیست."),
        ["Cannot write to the data folder."] = ("Loc101", "نوشتن در پوشه داده‌ها ممکن نیست."),
        ["Session expired. Please sign in again."] = ("Loc102", "نشست منقضی شده است. دوباره وارد شوید."),
        ["Signed out locally. Backend sign-out could not be confirmed."] = ("Loc103", "خروج محلی انجام شد. خروج از سرور تأیید نشد."),
        ["Backend connection unavailable."] = ("Loc104", "اتصال به سرور در دسترس نیست."),
        ["Configure CORLEONMATCH_API_URL with an HTTPS server or local HTTP endpoint."] = ("Loc105", "نشانی معتبر سرور را در تنظیمات استقرار مشخص کنید."),
        ["Not monitored"] = ("Loc107", "هنوز پایش نمی‌شود"),
        ["Upcoming"] = ("Loc108", "پیش رو"),
        ["Ongoing"] = ("Loc109", "در جریان"),
        ["Stale"] = ("Loc110", "به‌روز نیست"),
        ["Unavailable"] = ("Loc111", "در دسترس نیست"),
        ["Attendance"] = ("LocAttendance", "حضور بازیکنان"),
        ["Temporarily absent"] = ("LocAbsent", "غیبت موقت"),
        ["Mark absent"] = ("LocMarkAbsent", "ثبت غیبت"),
        ["Restore player"] = ("LocRestorePlayer", "بازگشت بازیکن"),
        ["Next round"] = ("LocNextRound", "راند بعد"),
        ["Playing"] = ("LocPlaying", "در حال بازی"),
        ["Finish Deathmatch"] = ("LocFinishDeathmatch", "پایان دث‌مچ"),
        ["Reset map"] = ("LocResetMap", "شروع مجدد نقشه"),
        ["Discard this map attempt and return to warmup?"] = ("LocResetMapConfirm", "این تلاش نقشه کنار گذاشته شود و گرم‌کردن از نو آغاز شود؟"),
        ["Discard this match attempt and restart the map?"] = ("LocResetStandaloneConfirm", "این تلاش مسابقه کنار گذاشته شود و نقشه از نو آغاز شود؟"),
        ["Resetting"] = ("LocResetting", "در حال شروع مجدد"),
        ["No tournaments"] = ("Loc112", "تورنمنتی وجود ندارد"),
        ["Assigned team"] = ("Loc113", "تیم تعیین‌شده"),
        ["Launch & Join"] = ("Loc114", "اجرای بازی و اتصال"),
        ["Read only"] = ("Loc115", "فقط نمایش"),
        ["Restoring session..."] = ("Loc106", "در حال بازیابی نشست..."),
        ["Connection check failed"] = ("Loc116", "بررسی اتصال ناموفق بود"),
        ["Check the server connection and try again. Your saved session has not been cleared."] = ("Loc117", "اتصال سرور را بررسی و دوباره تلاش کنید. نشست ذخیره‌شده پاک نشده است."),
        ["Retry"] = ("Loc118", "تلاش مجدد"),
        ["Game ID:"] = ("Loc95", "شناسه بازی:"),
        ["The server did not return a security token."] = ("Loc89", "سرور توکن امنیتی ارسال نکرد."),
    };

    private string _language = "English";
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Language => _language;
    public FlowDirection Direction => _language == "Persian" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    public FontFamily InterfaceFont => new(new Uri("pack://application:,,,/"), _language == "Persian" ? "./Assets/Fonts/#Vazirmatn, ./Assets/Fonts/#Geist, Segoe UI" : "./Assets/Fonts/#Geist, ./Assets/Fonts/#Vazirmatn, Segoe UI");
    public XmlLanguage XmlLanguage => XmlLanguage.GetLanguage(_language == "Persian" ? "fa-IR" : "en-US");

    public void Initialize()
    {
        string language = "English";
        try { if (File.Exists(PreferencePath)) language = File.ReadAllText(PreferencePath).Trim(); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        Apply(language, false);
    }

    public void Apply(string language, bool persist = true)
    {
        _language = language == "Persian" ? "Persian" : "English";
        foreach (var (english, entry) in Strings)
            Application.Current.Resources[entry.Key] = Translate(english);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Direction)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(XmlLanguage)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(InterfaceFont)));
        if (!persist) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PreferencePath)!);
            File.WriteAllText(PreferencePath, _language);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private string LocalizeDigits(string text) => _language == "Persian"
        ? string.Concat(text.Select(c => c >= '0' && c <= '9' ? (char)('۰' + c - '0') : c)) : text;

    public string FormatBytes(long bytes)
    {
        var units = new[] { "B", "KiB", "MiB", "GiB", "TiB" };
        var value = (double)bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return LocalizeDigits(value.ToString(unit == 0 ? "N0" : "N1", CultureInfo.GetCultureInfo(_language == "Persian" ? "fa-IR" : "en-US"))) + " " + units[unit];
    }

    public string FormatPercent(double fraction) => LocalizeDigits(fraction.ToString("P0",
        CultureInfo.GetCultureInfo(_language == "Persian" ? "fa-IR" : "en-US")));

    public string FormatTime(DateTimeOffset value) => LocalizeDigits(value.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture));

    public string FormatCount(int value)
    {
        var text=value.ToString(CultureInfo.InvariantCulture);
        return _language=="Persian"?string.Concat(text.Select(c=>c>='0'&&c<='9'?(char)('۰'+c-'0'):c)):text;
    }

    public string Translate(string value)
    {
        if (_language != "Persian") return value;
        if (Strings.TryGetValue(value, out var entry)) return entry.Persian.Length == 0 ? value : entry.Persian;
        if (value.StartsWith("Connected as ", StringComparison.Ordinal)) return "متصل: " + value["Connected as ".Length..];
        return value;
    }
}

// Bound values retain their original identifiers; only presentation is translated.
public sealed class AgentTranslationConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string text ? AgentLocalization.Instance.Translate(text) : value;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}
