using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

    
namespace Lesson_Planner
    {
        public class DayLessons
        {
            public DateTime Date { get; set; }
            public List<Lesson> Lessons { get; set; }
        }

        public partial class MainWindow : Window
        {
            private readonly DatabaseService db = new DatabaseService();
            private DateTime currentWeekStart;

            public MainWindow()
            {
                InitializeComponent();
                currentWeekStart = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek + 1); 
                LoadWeek();
                SetupReminders();
                LoadStudents();
            }

            private void LoadWeek()
            {
                var lessons = db.GetLessons();
                var weekLessons = lessons
                    .Where(l => l.DateTime.Date >= currentWeekStart && l.DateTime.Date < currentWeekStart.AddDays(6)).GroupBy(l => l.DateTime.Date)
                    .Select(g => new DayLessons
                    {
                        Date = g.Key,
                        Lessons = g.OrderBy(l => l.DateTime).ToList()
                    })
                    .ToList();

                var allDays = new List<DayLessons>();
                for (int i = 0; i < 6; i++)
                {
                    var date = currentWeekStart.AddDays(i);
                    var day = weekLessons.FirstOrDefault(d => d.Date == date) ?? new DayLessons { Date = date, Lessons = new List<Lesson>() };
                    allDays.Add(day);
                }

                LeftDays.ItemsSource = allDays.Take(3); 
                RightDays.ItemsSource = allDays.Skip(3).Take(3); 

                WeekTitle.Text = $"{currentWeekStart:dd MMMM} - {currentWeekStart.AddDays(5):dd MMMM yyyy}";
                UpdateIncomeStats();
            }

            private void LoadStudents()
            {
                var students = db.GetLessons().Select(l => l.StudentName).Distinct().ToList();
                StudentComboBox.ItemsSource = students;
            }

            private void AddLesson_Click(object sender, RoutedEventArgs e)
            {
                try
                {
                    var date = LessonDate.SelectedDate ?? DateTime.Today;
                    var time = TimeSpan.Parse(TimeText.Text);
                    var dateTime = date + time;

                    var lesson = new Lesson
                    {
                        DateTime = dateTime,
                        StudentName = StudentText.Text,
                        Price = decimal.Parse(PriceText.Text),
                        IsPaid = false
                    };

                    db.AddLesson(lesson);
                    LoadWeek();
                    LoadStudents();

                    StudentText.Text = "Имя ученика";
                    PriceText.Text = "1000";
                    TimeText.Text = "10:00";
                    LessonDate.SelectedDate = null;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }

            private void PayForMonth_Click(object sender, RoutedEventArgs e)
            {
                try
                {
                    if (StudentComboBox.SelectedItem == null || MonthPicker.SelectedDate == null)
                    {
                        MessageBox.Show("Выберите ученика и месяц!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    var selectedStudent = StudentComboBox.SelectedItem.ToString();
                    var selectedMonth = MonthPicker.SelectedDate.Value;
                    var monthStart = new DateTime(selectedMonth.Year, selectedMonth.Month, 1);
                    var monthEnd = monthStart.AddMonths(1).AddDays(-1);

                    db.PayForMonth(selectedStudent, monthStart, monthEnd);
                    LoadWeek();
                    MessageBox.Show($"Все занятия для {selectedStudent} за {selectedMonth:MMMM yyyy} оплачены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }

            private void PreviousWeek_Click(object sender, RoutedEventArgs e)
            {
                currentWeekStart = currentWeekStart.AddDays(-7);
                LoadWeek();
            }

            private void NextWeek_Click(object sender, RoutedEventArgs e)
            {
                currentWeekStart = currentWeekStart.AddDays(7);
                LoadWeek();
            }

            private void UpdateIncomeStats()
            {
                var now = DateTime.Now;
                var weekStart = now.AddDays(-((int)now.DayOfWeek + 6) % 7);
                var monthStart = new DateTime(now.Year, now.Month, 1);

                var weekIncome = db.GetIncome(weekStart);
                var monthIncome = db.GetIncome(monthStart);

                WeekIncomeText.Text = $"Доход за неделю: {weekIncome} ₽";
                MonthIncomeText.Text = $"Доход за месяц: {monthIncome} ₽";
            }

            private void SetupReminders()
            {
                var lessons = db.GetLessons();
                var upcomingLessons = lessons.FindAll(l => l.DateTime > DateTime.Now && l.DateTime < DateTime.Now.AddHours(24));

                foreach (var lesson in upcomingLessons)
                {
                    TimeSpan timeUntil = lesson.DateTime - DateTime.Now;
                    System.Threading.Timer timer = new System.Threading.Timer(
                        _ => Dispatcher.Invoke(() => ShowReminder(lesson)),
                        null,
                        (int)timeUntil.TotalMilliseconds,
                        Timeout.Infinite);
                }
            }

            private void ShowReminder(Lesson lesson)
            {
                MessageBox.Show($"Напоминание: занятие с {lesson.StudentName} в {lesson.DateTime:t}", "Напоминание", MessageBoxButton.OK, MessageBoxImage.Information);
            }

            private void PaymentCheckBox_Checked(object sender, RoutedEventArgs e)
            {
                var checkBox = (CheckBox)sender;
                int lessonId = (int)checkBox.Tag;
                db.UpdateLessonPayment(lessonId, true);
                UpdateIncomeStats();
            }

            private void PaymentCheckBox_Unchecked(object sender, RoutedEventArgs e)
            {
                var checkBox = (CheckBox)sender;
                int lessonId = (int)checkBox.Tag;
                db.UpdateLessonPayment(lessonId, false);
                UpdateIncomeStats();
            }
        }
    }
