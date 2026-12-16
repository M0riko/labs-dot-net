from pathlib import Path
from docx import Document
from docx.shared import Cm, Pt
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT
from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.units import mm
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, PageBreak, Preformatted

ROOT = Path(r"C:\Users\adide\OneDrive\Desktop\лаби дат нет")


def add_docx_title(doc, lab_no, topic, variant):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = p.add_run("Міністерство освіти і науки України\n")
    r.bold = True
    r.font.size = Pt(12)
    p.add_run("Вінницький національний технічний університет\n")
    p.add_run("Факультет інформаційних технологій та комп’ютерної інженерії\n")
    p.add_run("Кафедра ПЗ\n\n")
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = p.add_run(f"Практична робота №{lab_no} з дисципліни\n«Розробка проєктів засобами платформи .NET»")
    r.bold = True
    r.font.size = Pt(14)
    doc.add_paragraph()
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.add_run("Тема: ").bold = True
    p.add_run(topic)
    p = doc.add_paragraph()
    p.add_run("Варіант: ").bold = True
    p.add_run(variant)
    p = doc.add_paragraph()
    p.add_run("Виконав: ").bold = True
    p.add_run("студент групи 2ПІ-24Б\n")
    p.add_run("Перевірив:\n")
    p.add_run("Діденко А. В.\nПозур М. Ю.")
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.add_run("\n\nм. Вінниця – 2026")
    doc.add_page_break()


def add_code(doc, code):
    table = doc.add_table(rows=1, cols=1)
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = table.cell(0, 0)
    cell.text = code
    for paragraph in cell.paragraphs:
        paragraph.style = doc.styles["No Spacing"]
        for run in paragraph.runs:
            run.font.name = "Courier New"
            run.font.size = Pt(8)


def read_text(path):
    return Path(path).read_text(encoding="utf-8-sig")


def make_pdf(path, lab_no, topic, variant, summary, listing, named_vs_lambda=None):
    font_regular = r"C:\Windows\Fonts\arial.ttf"
    font_bold = r"C:\Windows\Fonts\arialbd.ttf"
    font_mono = r"C:\Windows\Fonts\cour.ttf"
    pdfmetrics.registerFont(TTFont("Arial", font_regular))
    pdfmetrics.registerFont(TTFont("ArialBold", font_bold))
    pdfmetrics.registerFont(TTFont("Courier", font_mono))

    doc = SimpleDocTemplate(str(path), pagesize=A4,
                            rightMargin=18*mm, leftMargin=18*mm,
                            topMargin=15*mm, bottomMargin=15*mm)
    styles = getSampleStyleSheet()
    title = ParagraphStyle("TitleUA", parent=styles["Title"], fontName="ArialBold",
                           fontSize=17, alignment=TA_CENTER, leading=22)
    heading = ParagraphStyle("HeadingUA", parent=styles["Heading1"], fontName="ArialBold",
                             fontSize=13, leading=16, textColor=colors.HexColor("#1f4e79"))
    body = ParagraphStyle("BodyUA", parent=styles["BodyText"], fontName="Arial",
                          fontSize=10, leading=14)
    mono = ParagraphStyle("MonoUA", parent=styles["Code"], fontName="Courier",
                          fontSize=6.5, leading=8)

    story = [
        Spacer(1, 34*mm),
        Paragraph("Міністерство освіти і науки України", title),
        Paragraph("Вінницький національний технічний університет", title),
        Paragraph("Факультет інформаційних технологій та комп’ютерної інженерії", body),
        Spacer(1, 12*mm),
        Paragraph(f"Практична робота №{lab_no}", title),
        Paragraph(f"з дисципліни «Розробка проєктів засобами платформи .NET»", body),
        Spacer(1, 12*mm),
        Paragraph(f"<b>Тема:</b> {topic}", body),
        Paragraph(f"<b>Варіант:</b> {variant}", body),
        Spacer(1, 28*mm),
        Paragraph("Виконав: студент групи 2ПІ-24Б", body),
        Paragraph("Перевірив: Діденко А. В., Позур М. Ю.", body),
        Spacer(1, 30*mm),
        Paragraph("м. Вінниця – 2026", title),
        PageBreak(),
    ]

    story += [Paragraph(f"ПРАКТИЧНА РОБОТА №{lab_no}", heading),
              Paragraph(f"<b>Тема:</b> {topic}", body),
              Paragraph(f"<b>Мета роботи:</b> навчитися застосовувати засоби мови C# для реалізації заданої предметної області, перевіряти введення даних, використовувати меню та відтворювати роботу програми у консольному застосунку.", body),
              Paragraph(f"<b>Варіант завдання:</b> {variant}", body),
              Paragraph("<b>Короткий опис реалізованого функціоналу</b>", heading)]
    for item in summary:
        story.append(Paragraph(item, body))

    story += [Paragraph("<b>Лістинг основних фрагментів програми</b>", heading)]
    for name, code in listing:
        story.append(Paragraph(name, heading))
        story.append(Preformatted(code, mono))
        story.append(Spacer(1, 3*mm))

    if named_vs_lambda:
        story += [Paragraph("<b>Порівняння іменованого методу та лямбда-виразу</b>", heading),
                  Preformatted(named_vs_lambda, mono),
                  Paragraph("Іменований метод доречний для складної або багаторазово використаної логіки. Лямбда-вираз зручний для короткого одноразового правила або обробника події.", body)]

    story += [
        Paragraph("<b>Посилання на репозиторій GitHub</b>", heading),
        Paragraph("https://github.com/M0riko/labs-dot-net", body),
        Paragraph("<b>Висновки</b>", heading),
        Paragraph("У роботі реалізовано консольний застосунок за заданим варіантом, у тому числі обробку введення, повторюване меню та граничні випадки роботи з даними.", body),
        Paragraph("Отримані навички забезпечують практичну основу для подальшої розробки .NET-застосунків та роботи з колекціями, делегатами, подіями або асинхронними джерелами даних.", body),
    ]
    doc.build(story)


def make_docx(path, lab_no, topic, variant, summary, listing, named_vs_lambda=None):
    doc = Document()
    section = doc.sections[0]
    section.top_margin = Cm(1.5)
    section.bottom_margin = Cm(1.5)
    section.left_margin = Cm(2)
    section.right_margin = Cm(1.5)

    add_docx_title(doc, lab_no, topic, variant)
    doc.add_heading(f"ПРАКТИЧНА РОБОТА №{lab_no}", level=1)
    doc.add_heading("Тема роботи", level=2)
    doc.add_paragraph(topic)
    doc.add_heading("Мета роботи", level=2)
    doc.add_paragraph(
        "Навчитися застосовувати засоби мови C# для реалізації заданої предметної області, "
        "перевіряти введення даних, використовувати меню та відтворювати роботу програми."
    )
    doc.add_heading("Короткий опис реалізованого функціоналу", level=2)
    for item in summary:
        doc.add_paragraph(item, style="List Bullet")

    doc.add_heading("Лістинг основних фрагментів програми", level=2)
    for name, code in listing:
        doc.add_heading(name, level=3)
        add_code(doc, code)

    if named_vs_lambda:
        doc.add_heading("Порівняння іменованого методу та лямбда-виразу", level=2)
        add_code(doc, named_vs_lambda)
        doc.add_paragraph(
            "Іменований метод доречний для складної або багаторазово використаної логіки. "
            "Лямбда-вираз зручний для короткого одноразового правила або обробника події."
        )

    doc.add_heading("Посилання на репозиторій GitHub", level=2)
    doc.add_paragraph("https://github.com/M0riko/labs-dot-net")
    doc.add_heading("Висновки", level=2)
    doc.add_paragraph(
        "У роботі реалізовано консольний застосунок за заданим варіантом, "
        "у тому числі обробку введення, повторюване меню та граничні випадки роботи з даними."
    )
    doc.add_paragraph(
        "Отримані навички є практичною основою для подальшої розробки .NET-застосунків "
        "та роботи з колекціями, делегатами, подіями або асинхронними джерелами даних."
    )
    doc.save(path)


playlist_files = [
    ("IPlayable.cs", read_text(ROOT / "PlaylistApp" / "IPlayable.cs")),
    ("Song.cs", read_text(ROOT / "PlaylistApp" / "Song.cs")),
    ("TrackStartedEventArgs.cs", read_text(ROOT / "PlaylistApp" / "TrackStartedEventArgs.cs")),
    ("Playlist.cs", read_text(ROOT / "PlaylistApp" / "Playlist.cs")),
]
playlist_main = read_text(ROOT / "PlaylistApp" / "Program.cs")

make_docx(ROOT / "Практична_робота_3.docx", 3,
          "Узагальнення, делегати, події та лямбда-вирази",
          "Варіант 2. Музичний плейлист",
          [
              "Реалізовано узагальнений клас Playlist<T> з обмеженням where T : IPlayable.",
              "Додано режими відтворення через Func<int, int, int>: по порядку, повтор, випадковий і зворотний.",
              "Реалізовано подію TrackStarted з власним класом-нащадком EventArgs та два підписники.",
              "Підписники реалізовано іменованим методом і лямбда-виразом із збереженням історії.",
              "Меню дозволяє додавати треки, змінювати режим, переходити до наступного треку та переглядати історію."
          ],
          playlist_files + [("Program.cs — фрагмент меню та обробників", playlist_main[:12000])],
          "static void LogTrackStarted(object? sender, TrackStartedEventArgs<Song> e)\n"
          "{\n    Console.WriteLine($\"Зараз грає: {e.Track.Title}\");\n}\n\n"
          "playlist.TrackStarted += (sender, e) => history.Add(e.Track);")

make_pdf(ROOT / "Практична_робота_3.pdf", 3,
         "Узагальнення, делегати, події та лямбда-вирази",
         "Варіант 2. Музичний плейлист",
         [
             "Реалізовано узагальнений клас Playlist<T> з обмеженням where T : IPlayable.",
             "Додано режими відтворення через Func<int, int, int>: по порядку, повтор, випадковий і зворотний.",
             "Реалізовано подію TrackStarted з власним класом-нащадком EventArgs та два підписники.",
             "Підписники реалізовано іменованим методом і лямбда-виразом із збереженням історії.",
             "Меню дозволяє додавати треки, змінювати режим, переходити до наступного треку та переглядати історію."
         ],
         playlist_files + [("Program.cs — фрагмент меню та обробників", playlist_main[:12000])],
         "static void LogTrackStarted(object? sender, TrackStartedEventArgs<Song> e)\n"
         "{\n    Console.WriteLine($\"Зараз грає: {e.Track.Title}\");\n}\n\n"
         "playlist.TrackStarted += (sender, e) => history.Add(e.Track);")

gradebook = read_text(ROOT / "GradebookLinq" / "Program.cs")
make_docx(ROOT / "Практична_робота_4.docx", 4,
          "LINQ to Objects та асинхронне програмування",
          "Варіант 2. Зведена відомість успішності",
          [
              "Описано записи Student та Grade і заповнено список студентів деканату.",
              "Реалізовано три асинхронні джерела для кафедр математики, програмування та англійської мови.",
              "Додано одночасне завантаження через Task.WhenAll і послідовне завантаження із Stopwatch.",
              "Реалізовано рейтинг, середні бали за групами й предметами, боржників і відбір за порогом.",
              "Рейтинг асинхронно зберігається у читабельний JSON-файл.",
              "Оброблено випадок студента Романенко Анни, для якого немає жодної оцінки."
          ],
          [("Program.cs", gradebook)],
          "var studentGrades = _grades.Where(grade => grade.StudentName == student.Name).ToList();\n"
          "var ranking = Students.Select(student => new\n"
          "{ student.Name, Average = studentGrades.Count == 0 ? null : studentGrades.Average() });")

make_pdf(ROOT / "Практична_робота_4.pdf", 4,
         "LINQ to Objects та асинхронне програмування",
         "Варіант 2. Зведена відомість успішності",
         [
             "Описано записи Student та Grade і заповнено список студентів деканату.",
             "Реалізовано три асинхронні джерела для кафедр математики, програмування та англійської мови.",
             "Додано одночасне завантаження через Task.WhenAll і послідовне завантаження із Stopwatch.",
             "Реалізовано рейтинг, середні бали за групами й предметами, боржників і відбір за порогом.",
             "Рейтинг асинхронно зберігається у читабельний JSON-файл.",
             "Оброблено випадок студента Романенко Анни, для якого немає жодної оцінки."
         ],
         [("Program.cs", gradebook)],
         "var studentGrades = _grades.Where(grade => grade.StudentName == student.Name).ToList();\n"
         "var ranking = Students.Select(student => new\n"
         "{ student.Name, Average = studentGrades.Count == 0 ? null : studentGrades.Average() });")

PRACTICAL5 = ROOT / "Практична_робота_5"
hotel_api = read_text(PRACTICAL5 / "Hotel.Api" / "Program.cs")
hotel_context = read_text(PRACTICAL5 / "Hotel.DAL" / "Data" / "AppDbContext.cs")
rooms_controller = read_text(PRACTICAL5 / "Hotel.Api" / "Controllers" / "RoomsController.cs")
room_types_controller = read_text(PRACTICAL5 / "Hotel.Api" / "Controllers" / "RoomTypesController.cs")
hotel_dtos = read_text(PRACTICAL5 / "Hotel.Api" / "Dtos" / "HotelDtos.cs")

hotel_listing = [
    ("Program.cs — налаштування застосунку", hotel_api),
    ("AppDbContext.cs — конфігурація моделі даних", hotel_context),
    ("RoomsController.cs — CRUD для номерів готелю", rooms_controller),
    ("RoomTypesController.cs — CRUD для типів номерів", room_types_controller),
    ("HotelDtos.cs — моделі даних API", hotel_dtos),
]

hotel_summary = [
    "Створено RESTful Web API засобами ASP.NET Core та контролери для типів номерів і номерів готелю.",
    "Реалізовано багаторівневу структуру проєкту: веб-шар, DAL і моделі сутностей.",
    "Для збереження даних використано SQLite та Entity Framework Core з контекстом AppDbContext.",
    "Для типів номерів і номерів реалізовано операції GET, POST, PUT і DELETE.",
    "Додано DTO-класи й методи перетворення сутностей у представлення API.",
    "Передбачено перевірку існування записів, унікальності номера та повернення HTTP-кодів 404 і 409."
]

make_docx(PRACTICAL5 / "Практична_робота_5.docx", 5,
          "Розробка RESTful Web API засобами ASP.NET Core",
          "Варіант 2. Готель",
          hotel_summary,
          hotel_listing)

make_pdf(PRACTICAL5 / "Практична_робота_5.pdf", 5,
         "Розробка RESTful Web API засобами ASP.NET Core",
         "Варіант 2. Готель",
         hotel_summary,
         hotel_listing)

print("Reports generated.")
