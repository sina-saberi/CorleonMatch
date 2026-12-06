import type { en } from './en'

type TranslationShape<T> = { [K in keyof T]: T[K] extends string ? string : TranslationShape<T[K]> }

export const fa = {
  "common": {
    "close": "بستن",
    "loading": "در حال بارگذاری…",
    "retry": "تلاش مجدد",
    "connectionError": "اتصال به سرور برقرار نشد.",
    "notFound": "صفحه یافت نشد",
    "returnHome": "بازگشت به پیشخوان",
    "more": "بیشتر",
    "comingSoon": "{{name}} – به‌زودی",
    "changeLanguage": "تغییر زبان به انگلیسی"
  },
  "dashboard": {
    "monthlyHighlights": "بهترین عملکردهای ماه",
    "mostKills": "بیشترین کیل",
    "bestClutch": "بهترین کلاچ",
    "clutchValue": "{{one}} در برابر {{four}}",
    "longestStreak": "بیشترین استریک",
    "recentMatches": "آخرین مسابقات",
    "victory": "پیروزی",
    "defeat": "شکست",
    "recentActivity": "اعلان‌ها و فعالیت‌های اخیر",
    "activityRegistered": "تیم {{team}} در {{cup}} ثبت‌نام کرد.",
    "activityResult": "نتیجه مسابقه: {{alpha}} {{score}} {{nova}}.",
    "activityJoined": "بازیکن {{name}} به جمع بازیکنان پیوست.",
    "activityRules": "قوانین تورنمنت زمستانی به‌روزرسانی شد.",
    "minutesAgo": "{{value}} دقیقه پیش",
    "hoursAgo": "{{value}} ساعت پیش",
    "skillComparison": "مقایسه مهارت بازیکن",
    "aim": "هدف‌گیری",
    "recoil": "کنترل لگد",
    "awareness": "آگاهی محیطی",
    "teamwork": "کار تیمی",
    "survival": "بقا",
    "you": "شما",
    "playerAverage": "میانگین بازیکنان",
    "overallRating": "امتیاز کل",
    "monthlyRank": "رتبه ماه",
    "favoriteWeapons": "سلاح‌های محبوب",
    "matchPerformance": "عملکرد مسابقات",
    "topPlayers": "برترین بازیکنان ماه",
    "matchCount": "تعداد مسابقات",
    "last30Days": "۳۰ روز اخیر",
    "summary": "خلاصه پیشخوان",
    "totalPlayers": "کل بازیکنان",
    "activeTournaments": "مسابقات فعال",
    "winRate": "نرخ پیروزی کل",
    "playerReadiness": "آمادگی بازیکنان",
    "dataUnavailable": "در انتظار داده",
    "nextTournament": "مسابقه بعدی",
    "tournamentUnavailable": "اطلاعات مسابقه در دسترس نیست",
    "scheduleUnavailable": "زمان‌بندی در دسترس نیست",
    "bannerDescription": "مرکز مدیریت و بردزارۛ� مسابقات"
  },
  "navigation": {
    "dashboard": "پیشخوان",
    "tournaments": "مسابقات",
    "players": "بازیکنان",
    "profile": "پروفایل",
    "reports": "گزارش‌ها",
    "settings": "تنظیمات",
    "main": "ناوبری اصلی",
    "mobile": "ناوبری موبایل"
  },
  "header": {
    "notifications": "اعلان‌ها (به‌زودی)",
    "messages": "پیام‌ها (به‌زودی)",
    "signOut": "خروج",
    "signingOut": "در حال خروج…",
    "signOutError": "خروج از حساب ناموفق بود. دوباره تلاش کنید."
  },
  "auth": {
    "signIn": "ورود",
    "description": "وارد حساب CorleonMatch شوید.",
    "username": "نام کاربری",
    "password": "رمز عبور",
    "signingIn": "در حال ورود…",
    "invalidCredentials": "نام کاربری یا رمز عبور اشتباه است.",
    "signInError": "ورود ناموفق بود. دوباره تلاش کنید."
  }
} satisfies TranslationShape<typeof en>
