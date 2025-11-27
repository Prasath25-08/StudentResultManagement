using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StudentResultManagement
{
    // Represents marks for a single subject
    public class SubjectResult
    {
        public string SubjectName { get; set; } = "";
        public double MarksObtained { get; set; }
        public double MaxMarks { get; set; } = 100;

        [JsonIgnore]
        public double Percentage => MaxMarks <= 0 ? 0 : (MarksObtained / MaxMarks) * 100;

        public string GetGrade()
        {
            var p = Percentage;
            if (p >= 90) return "A+";
            if (p >= 80) return "A";
            if (p >= 70) return "B+";
            if (p >= 60) return "B";
            if (p >= 50) return "C";
            if (p >= 35) return "D";
            return "F";
        }
    }

    // Represents a student with multiple subject results
    public class Student
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = "";
        public string RollNumber { get; set; } = "";
        public List<SubjectResult> Subjects { get; set; } = new List<SubjectResult>();


        [JsonIgnore]
        public double TotalMarksObtained => Subjects.Sum(s => s.MarksObtained);

        [JsonIgnore]
        public double TotalMaxMarks => Subjects.Sum(s => s.MaxMarks);

        [JsonIgnore]
        public double OverallPercentage => TotalMaxMarks <= 0 ? 0 : (TotalMarksObtained / TotalMaxMarks) * 100;

        public string OverallGrade()
        {
            var p = OverallPercentage;
            if (p >= 90) return "A+";
            if (p >= 80) return "A";
            if (p >= 70) return "B+";
            if (p >= 60) return "B";
            if (p >= 50) return "C";
            if (p >= 35) return "D";
            return "F";
        }

        public bool HasFailed() => Subjects.Any(s => s.GetGrade() == "F");
    }

    // Handles storing, retrieving and manipulating students
    public class ResultManager
    {
        private readonly string _filePath;
        private readonly List<Student> _students;

        public ResultManager(string filePath)
        {
            _filePath = filePath;
            _students = LoadFromFile();
        }

        private List<Student> LoadFromFile()
        {
            try
            {
                if (!File.Exists(_filePath)) return new List<Student>();
                var json = File.ReadAllText(_filePath);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var list = JsonSerializer.Deserialize<List<Student>>(json, options);
                return list ?? new List<Student>();
            }
            catch
            {
                // In production, log the error. For now, return empty list.
                return new List<Student>();
            }
        }

        private void SaveToFile()
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(_students, options);
            File.WriteAllText(_filePath, json);
        }

        // CRUD operations
        public IReadOnlyList<Student> GetAllStudents() => _students.AsReadOnly();

        public Student GetStudentByRoll(string roll) =>
            _students.FirstOrDefault(s => string.Equals(s.RollNumber, roll, StringComparison.OrdinalIgnoreCase));

        public void AddStudent(Student student)
        {
            if (_students.Any(s => s.RollNumber.Equals(student.RollNumber, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("A student with same roll number already exists.");

            _students.Add(student);
            SaveToFile();
        }

        public void UpdateStudent(Student updated)
        {
            var idx = _students.FindIndex(s => s.Id == updated.Id);
            if (idx == -1) throw new InvalidOperationException("Student not found.");
            _students[idx] = updated;
            SaveToFile();
        }

        public void DeleteStudent(Guid studentId)
        {
            var removed = _students.RemoveAll(s => s.Id == studentId);
            if (removed > 0) SaveToFile();
        }

        public void AddSubjectToStudent(string roll, SubjectResult subject)
        {
            var student = GetStudentByRoll(roll);
            if (student == null) throw new InvalidOperationException("Student not found.");
            student.Subjects.Add(subject);
            SaveToFile();
        }

        public void RemoveSubjectFromStudent(string roll, string subjectName)
        {
            var student = GetStudentByRoll(roll);
            if (student == null) throw new InvalidOperationException("Student not found.");
            var removed = student.Subjects.RemoveAll(s => s.SubjectName.Equals(subjectName, StringComparison.OrdinalIgnoreCase));
            if (removed > 0) SaveToFile();
        }
    }

    internal class Program
    {
        private static ResultManager manager = new ResultManager("students.json");

        private static void Main(string[] args)
        {
            Console.WriteLine("Student Result Management System (Console)");
            while (true)
            {
                ShowMenu();
                var choice = Console.ReadLine()?.Trim();
                try
                {
                    switch (choice)
                    {
                        case "1": CreateStudent(); break;
                        case "2": AddSubject(); break;
                        case "3": ViewAllStudents(); break;
                        case "4": ViewStudentByRoll(); break;
                        case "5": DeleteStudent(); break;
                        case "6": EditStudentName(); break;
                        case "0": return;
                        default: Console.WriteLine("Invalid option. Try again."); break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                }

                Console.WriteLine("\nPress Enter to continue...");
                Console.ReadLine();
                Console.Clear();
            }
        }

        private static void ShowMenu()
        {
            Console.WriteLine("1. Create Student");
            Console.WriteLine("2. Add Subject Result to Student");
            Console.WriteLine("3. View All Students");
            Console.WriteLine("4. View Student by Roll Number");
            Console.WriteLine("5. Delete Student");
            Console.WriteLine("6. Edit Student Name");
            Console.WriteLine("0. Exit");
            Console.Write("Select option: ");
        }

        private static void CreateStudent()
        {
            Console.Write("Enter student name: ");
            var name = Console.ReadLine()?.Trim() ?? "";
            Console.Write("Enter roll number: ");
            var roll = Console.ReadLine()?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(roll))
            {
                Console.WriteLine("Name and Roll number are required.");
                return;
            }

            var student = new Student { Name = name, RollNumber = roll };
            manager.AddStudent(student);
            Console.WriteLine($"Student created. ID: {student.Id}");
        }

        private static void AddSubject()
        {
            Console.Write("Enter student's roll number: ");
            var roll = Console.ReadLine()?.Trim() ?? "";
            var student = manager.GetStudentByRoll(roll);
            if (student == null) { Console.WriteLine("Student not found."); return; }

            Console.Write("Subject name: ");
            var subj = Console.ReadLine()?.Trim() ?? "";
            Console.Write("Marks obtained: ");
            if (!double.TryParse(Console.ReadLine(), out var marks)) { Console.WriteLine("Invalid marks."); return; }
            Console.Write("Max marks (default 100): ");
            var maxInput = Console.ReadLine();
            double max = 100;
            if (!string.IsNullOrWhiteSpace(maxInput) && !double.TryParse(maxInput, out max)) { Console.WriteLine("Invalid max marks."); return; }

            var subjectResult = new SubjectResult
            {
                SubjectName = subj,
                MarksObtained = marks,
                MaxMarks = max <= 0 ? 100 : max
            };

            manager.AddSubjectToStudent(roll, subjectResult);
            Console.WriteLine($"Added {subj} to student {student.Name}. Subject %: {subjectResult.Percentage:F2} Grade: {subjectResult.GetGrade()}");
        }

        private static void ViewAllStudents()
        {
            var all = manager.GetAllStudents();
            if (!all.Any()) { Console.WriteLine("No students found."); return; }

            foreach (var s in all)
            {
                PrintStudentSummary(s);
                Console.WriteLine(new string('-', 40));
            }
        }

        private static void ViewStudentByRoll()
        {
            Console.Write("Enter roll number: ");
            var roll = Console.ReadLine()?.Trim() ?? "";
            var s = manager.GetStudentByRoll(roll);
            if (s == null) { Console.WriteLine("Student not found."); return; }
            PrintStudentDetails(s);
        }

        private static void DeleteStudent()
        {
            Console.Write("Enter roll number of student to delete: ");
            var roll = Console.ReadLine()?.Trim() ?? "";
            var s = manager.GetStudentByRoll(roll);
            if (s == null) { Console.WriteLine("Student not found."); return; }
            manager.DeleteStudent(s.Id);
            Console.WriteLine("Student deleted.");
        }

        private static void EditStudentName()
        {
            Console.Write("Enter roll number: ");
            var roll = Console.ReadLine()?.Trim() ?? "";
            var s = manager.GetStudentByRoll(roll);
            if (s == null) { Console.WriteLine("Student not found."); return; }
            Console.Write($"Current name: {s.Name}. Enter new name: ");
            var newName = Console.ReadLine()?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(newName)) { Console.WriteLine("Name cannot be empty."); return; }
            s.Name = newName;
            manager.UpdateStudent(s);
            Console.WriteLine("Student name updated.");
        }

        private static void PrintStudentSummary(Student s)
        {
            Console.WriteLine($"Name: {s.Name} | Roll: {s.RollNumber} | Subjects: {s.Subjects.Count} | Overall %: {s.OverallPercentage:F2} | Grade: {s.OverallGrade()} | Failed: {s.HasFailed()}");
        }

        private static void PrintStudentDetails(Student s)
        {
            Console.WriteLine($"ID: {s.Id}");
            Console.WriteLine($"Name: {s.Name}");
            Console.WriteLine($"Roll: {s.RollNumber}");
            Console.WriteLine($"Overall Percentage: {s.OverallPercentage:F2}");
            Console.WriteLine($"Overall Grade: {s.OverallGrade()}");
            Console.WriteLine($"Failed Any Subject: {s.HasFailed()}");
            Console.WriteLine("Subjects:");
            if (!s.Subjects.Any()) Console.WriteLine("  No subjects recorded.");
            else
            {
                foreach (var subj in s.Subjects)
                {
                    Console.WriteLine($"  - {subj.SubjectName}: {subj.MarksObtained}/{subj.MaxMarks} => {subj.Percentage:F2}% => Grade {subj.GetGrade()}");
                }
            }
        }
    }
}

