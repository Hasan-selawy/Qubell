import json
from pathlib import Path

root = Path(r"C:\Dev\Personal\qubell\web\src\i18n\messages")

en = {
    "metaTitle": "Qubell: Tap Ready. The right guest looks up.",
    "metaDescription": "A pickup pager in the guest's browser. Staff mark an order ready, and that guest's phone tells them to collect it. No app and no account.",
    "heroLine1": "Tap Ready.",
    "heroLine2": "The right guest looks up.",
    "heroBody": "Qubell is a pickup pager that runs in your guests' browsers. Staff mark an order ready at the counter, and that guest's phone tells them to come and collect it. Nothing to install, and nobody shouting numbers across the room.",
    "eyebrow": "Order pickup, called on the guest's own phone",
    "facts": ["No app", "No guest account", "Arabic and English"],
    "atCounter": "At the counter",
    "sampleLabel": "Interactive example · sample orders",
    "onPhone": "On the guest's phone",
    "ahead": "{count} orders ahead of yours",
    "guestNext": "You're next",
    "markReady": "Mark {number} ready",
    "navGuest": "Guest",
    "navCounter": "Counter",
    "navOwners": "Owners",
    "howTitle": "One line. Two sides of it.",
    "howLead": "Everything Qubell does happens along the pass: what your staff tap on one side, and what the guest sees on the other.",
    "steps": [
        {
            "counter": "Take the order the way you always do, then add its number: typed from the receipt, or assigned automatically.",
            "guest": "Leaves the till with a QR code on a slip.",
        },
        {
            "counter": "Keep working. The board holds every open order, oldest first.",
            "guest": "Scans the code and the order page opens in the browser. No name, phone number or account is asked for.",
        },
        {
            "counter": "Tap Ready.",
            "guest": "The page changes at once and says where to collect. If they chose to follow the order, the phone alerts them too, where the browser allows it.",
        },
        {
            "counter": "Hand it over and tap Collected. Tapped too early? Undo it within three minutes.",
            "guest": "Sees the order is complete, plus your review link if you have set one.",
        },
    ],
    "guestTitle": "A page, not an app.",
    "guestLead": "These are the real guest states. They carry your restaurant's name and colour, show how many orders are still ahead, and turn unmistakable when it is time to collect.",
    "initials": "LC",
    "shots": [
        {"caption": "Preparing, 3 orders ahead", "status": "Preparing", "detail": "3 orders ahead of yours"},
        {"caption": "You're next", "status": "Preparing", "detail": "You're next"},
        {"caption": "Ready to collect", "status": "Ready", "detail": "Collect it at the counter", "ready": True},
    ],
    "count3": "3 ahead",
    "queueTitle": "Orders ahead, never minutes.",
    "queueLead": "Qubell counts the orders still being prepared before this one at the same branch. It does not guess a waiting time.",
    "counterTitle": "Made for the rush.",
    "counterLead": "One board per branch. Big numbers, one obvious action per order, and nothing that needs a refresh.",
    "autoTitle": "Automatic numbering",
    "autoBody": "Tap New order and Qubell assigns the next number, then opens the QR slip.",
    "manualTitle": "Receipt numbers",
    "manualBody": "Or type the number already printed on the receipt. That mode is set for the restaurant, not switched at the counter.",
    "undoTitle": "Undo stays local",
    "undoBody": "Undo Ready any time it is still ready. Undo Collected only within three minutes. Cancel is confirmed, and it cannot be undone.",
    "ownersTitle": "Your name on their screen. Every branch on yours.",
    "ownersLead": "Guests see your colour. You see orders, prep time and pickup time for each branch. Sample colours below are a preview only.",
    "faqTitle": "Questions worth asking",
    "closingTitle": "Try the rush yourself.",
    "closingBody": "The demo is the real cashier and a guest phone, with no login. Or write to us and we will set the restaurant up.",
    "faqs": [
        {"q": "Do guests need an app or an account?", "a": "No. They scan the QR and their order opens in the browser."},
        {"q": "How do guests know their order is ready?", "a": "When your staff tap Ready, the page changes at once. If the guest chose to follow the order, their phone alerts them where the browser allows it."},
        {"q": "Can Qubell connect to our POS?", "a": "Numbering is manual or automatic inside Qubell today. If you want a POS connection, write to us and we will talk it through. There is no ready-made integration to switch on."},
        {"q": "Who confirms that an order was collected?", "a": "Your counter staff, once they hand it over. Guests cannot change the status."},
        {"q": "Does it show a pickup time?", "a": "No. It shows how many orders are still ahead, then Ready when staff say so. Ready means ready."},
        {"q": "What do guests have to share?", "a": "Nothing. No name, no phone number, no sign-up."},
        {"q": "Can I use my branding and multiple branches?", "a": "Yes. Add your logo and colours. Each branch gets its own sign-in, and you see them together."},
        {"q": "Does Qubell support Arabic?", "a": "Yes, fully, from right to left."},
    ],
}

ar = {
    "metaTitle": "Qubell: اضغط «جاهز». فينتبه صاحب الطلب.",
    "metaDescription": "منبّه استلام يعمل في متصفح الزائر. الموظف يعلّم الطلب جاهزاً، وجوال ذلك الزائر يدعوه لاستلامه. بدون تطبيق وبدون حساب.",
    "heroLine1": "اضغط «جاهز».",
    "heroLine2": "فينتبه صاحب الطلب.",
    "heroBody": "Qubell منبّه استلام يعمل في متصفح الزائر. يعلّم الموظف الطلب جاهزاً على الكاونتر، فيخبر جوال ذلك الزائر أنه حان وقت الاستلام. لا شيء يُثبَّت، ولا أحد ينادي الأرقام في الصالة.",
    "eyebrow": "استلام الطلب، على جوال الزائر نفسه",
    "facts": ["بدون تطبيق", "بدون حساب للزائر", "عربي وإنجليزي"],
    "atCounter": "على الكاونتر",
    "sampleLabel": "مثال تفاعلي · طلبات للعرض",
    "onPhone": "على جوال الزائر",
    "ahead": "{count} طلبات قبلك",
    "guestNext": "طلبك التالي",
    "markReady": "علّم {number} جاهزاً",
    "navGuest": "الزائر",
    "navCounter": "الكاونتر",
    "navOwners": "المالكون",
    "howTitle": "خطّ واحد… وطرفان.",
    "howLead": "كل ما يفعله Qubell يجري على هذا الخط: ما يضغطه موظفوك في طرف، وما يراه الزائر في الطرف الآخر.",
    "steps": [
        {
            "counter": "خذ الطلب كما تفعل دائماً، ثم أضف رقمه: من الإيصال، أو يعيّنه Qubell تلقائياً.",
            "guest": "يخرج من الصندوق وبيده إيصال عليه رمز QR.",
        },
        {
            "counter": "واصل العمل. اللوحة تحمل كل طلب مفتوح، الأقدم أولاً.",
            "guest": "يمسح الرمز فتفتح صفحة الطلب في المتصفح. لا يُطلب اسم ولا رقم جوال ولا حساب.",
        },
        {
            "counter": "اضغط «جاهز».",
            "guest": "تتبدّل الصفحة فوراً وتقول أين يستلم. وإن اختار متابعة الطلب، ينبّهه الجوال حيث يسمح المتصفح.",
        },
        {
            "counter": "سلّم الطلب واضغط «تم الاستلام». ضغطت قبل الأوان؟ تراجع خلال ثلاث دقائق.",
            "guest": "يرى أن الطلب اكتمل، ومعه رابط تقييمك إن كنت قد أضفته.",
        },
    ],
    "guestTitle": "صفحة… لا تطبيق.",
    "guestLead": "هذه حالات شاشة الزائر نفسها. تحمل اسم مطعمك ولونه، وتبيّن كم طلباً ما زال أمامه، وتصير واضحة حين يحين الاستلام.",
    "initials": "م ل",
    "shots": [
        {"caption": "قيد التحضير، 3 طلبات قبله", "status": "قيد التحضير", "detail": "3 طلبات قبلك"},
        {"caption": "طلبك التالي", "status": "قيد التحضير", "detail": "طلبك التالي"},
        {"caption": "جاهز للاستلام", "status": "جاهز", "detail": "استلمه من الكاونتر", "ready": True},
    ],
    "count3": "3 قبلك",
    "queueTitle": "طلبات أمامك، لا دقائق.",
    "queueLead": "يعدّ Qubell الطلبات التي ما زالت تُحضَّر قبل هذا الطلب في الفرع نفسه. لا يخمّن وقت انتظار.",
    "counterTitle": "مصمَّم لساعة الزحمة.",
    "counterLead": "لوحة واحدة لكل فرع. أرقام كبيرة، وإجراء واضح لكل طلب، من غير تحديث للصفحة.",
    "autoTitle": "ترقيم تلقائي",
    "autoBody": "اضغط «طلب جديد» فيعطيك Qubell الرقم التالي مع رمز QR.",
    "manualTitle": "أرقام الإيصال",
    "manualBody": "أو اكتب الرقم المطبوع على الإيصال. طريقة الترقيم تُضبط للمطعم، ولا تُبدَّل من الكاونتر.",
    "undoTitle": "التراجع يبقى عند الكاونتر",
    "undoBody": "تراجع عن «جاهز» ما دام الطلب جاهزاً. تراجع عن الاستلام خلال ثلاث دقائق فقط. الإلغاء يحتاج تأكيداً، ولا يُتراجع عنه.",
    "ownersTitle": "اسمك على شاشتهم. وكل فروعك على شاشتك.",
    "ownersLead": "الزائر يرى لونك. وأنت ترى الطلبات ووقت التحضير ووقت الاستلام لكل فرع. الألوان في الأسفل معاينة فقط.",
    "faqTitle": "أسئلة في محلّها",
    "closingTitle": "جرّب ساعة الزحمة بنفسك.",
    "closingBody": "التجربة هي الكاونتر وجوال الزائر، من غير تسجيل دخول. أو راسلنا ونجهّز المطعم.",
    "faqs": [
        {"q": "الزائر يحتاج تطبيقاً أو حساباً؟", "a": "لا. يمسح الرمز وطلبه يفتح في المتصفح."},
        {"q": "كيف يعرف الزائر أن طلبه جاهز؟", "a": "حين يضغط الموظف «جاهز» تتبدّل الصفحة فوراً. وإن اختار الزائر متابعة الطلب، ينبّهه جواله حيث يسمح المتصفح."},
        {"q": "هل يربط Qubell مع الكاشير؟", "a": "الترقيم اليوم يدوي أو تلقائي داخل Qubell. إن أردت ربطاً مع الكاشير فراسلنا ونتحدث فيه. لا يوجد ربط جاهز يُشغَّل من الإعدادات."},
        {"q": "من يؤكد أن الطلب استُلم؟", "a": "موظف الكاونتر بعد التسليم. الزائر لا يغيّر حالة الطلب."},
        {"q": "هل يظهر وقت متوقع للاستلام؟", "a": "لا. يظهر كم طلباً ما زال أمامه، ثم «جاهز» حين يقول الموظف ذلك. جاهز يعني جاهزاً فعلاً."},
        {"q": "ماذا يشارك الزائر؟", "a": "لا شيء. لا اسم ولا رقم جوال ولا تسجيل."},
        {"q": "هل أضع علامتي وأكثر من فرع؟", "a": "نعم. شعارك وألوانك، ولكل فرع دخول خاص، وتراها معاً."},
        {"q": "هل يدعم Qubell العربية؟", "a": "نعم، كاملة ومن اليمين إلى اليسار."},
    ],
}

for name, patch in (("en.json", en), ("ar.json", ar)):
    path = root / name
    data = json.loads(path.read_text(encoding="utf-8"))
    data["landing"].update(patch)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    text = path.read_text(encoding="utf-8")
    if "\ufffd" in text:
        raise SystemExit(f"replacement char in {name}")
    print(name, "ok", "جرّب الآن" in text or "Try it now" in text)
