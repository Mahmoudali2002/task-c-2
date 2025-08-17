

using System;
using System.Collections.Generic;
using System.Linq;

namespace ExamSystemConsole
{
    // ====================== Models & Enums ======================
    public enum DifficultyLevel
    {
        Easy = 1,
        Hard = 2
    }

    public abstract class Question
    {
        public string Content { get; protected set; } = "";
        public int Points { get; protected set; } = 1;
        public DifficultyLevel Difficulty { get; protected set; } = DifficultyLevel.Easy;

        public abstract string Type { get; }


        public abstract void AskAndEvaluate(out bool isCorrect, out string studentAnswerString, out string correctAnswerString);

        protected static void PrintHeader(Question q, int index, int total)
        {
            Console.WriteLine(new string('=', 60));
            Console.WriteLine($"Q{index}/{total} [{q.Type}] [{q.Difficulty}] (+{q.Points})");
            Console.WriteLine(new string('-', 60));
            Console.WriteLine(q.Content);
        }
    }














    public class TrueFalseQuestion : Question
    {
        // 1 => True, 2 => False
        public int CorrectIndex { get; private set; } = 1;

        public TrueFalseQuestion(string content, int points, DifficultyLevel difficulty, int correctIndex)
        {
            Content = content;
            Points = Math.Max(1, points);
            Difficulty = difficulty;
            CorrectIndex = (correctIndex == 2) ? 2 : 1;
        }

        public override string Type => "True/False";

        public override void AskAndEvaluate(out bool isCorrect, out string studentAnswerString, out string correctAnswerString)
        {
            PrintHeader(this, ExamRuntimeContext.CurrentQuestionNumber, ExamRuntimeContext.TotalQuestions);
            Console.WriteLine("1) True   2) False");
            int ans = InputHelper.ReadInt("Choose (1 or 2): ", v => v == 1 || v == 2, "Please enter 1 or 2 only.");
            isCorrect = ans == CorrectIndex;
            studentAnswerString = ans == 1 ? "True" : "False";
            correctAnswerString = CorrectIndex == 1 ? "True" : "False";
        }
    }












    public class SingleChoiceQuestion : Question
    {
        public List<string> Options { get; private set; }
        public int CorrectIndex { get; private set; }

        public SingleChoiceQuestion(string content, int points, DifficultyLevel difficulty, List<string> options, int correctIndex)
        {
            Content = content;
            Points = Math.Max(1, points);
            Difficulty = difficulty;
            Options = options ?? new List<string>();
            if (Options.Count < 2) throw new ArgumentException("Single Choice needs at least 2 options.");
            if (correctIndex < 1 || correctIndex > Options.Count) throw new ArgumentException("Correct index out of range.");
            CorrectIndex = correctIndex;
        }

        public override string Type => "Single Choice";

        public override void AskAndEvaluate(out bool isCorrect, out string studentAnswerString, out string correctAnswerString)
        {
            PrintHeader(this, ExamRuntimeContext.CurrentQuestionNumber, ExamRuntimeContext.TotalQuestions);
            for (int i = 0; i < Options.Count; i++)
                Console.WriteLine($"{i + 1}) {Options[i]}");

            int ans = InputHelper.ReadInt($"Choose an answer number from 1 to {Options.Count}: ",
                                          v => v >= 1 && v <= Options.Count,
                                          "Number out of range.");
            isCorrect = ans == CorrectIndex;
            studentAnswerString = $"{ans}) {Options[ans - 1]}";
            correctAnswerString = $"{CorrectIndex}) {Options[CorrectIndex - 1]}";
        }
    }











    public class MultipleChoiceQuestion : Question
    {
        public List<string> Options { get; private set; }
        public HashSet<int> CorrectIndices { get; private set; }

        public MultipleChoiceQuestion(string content, int points, DifficultyLevel difficulty, List<string> options, IEnumerable<int> correctIndices)
        {
            Content = content;
            Points = Math.Max(1, points);
            Difficulty = difficulty;
            Options = options ?? new List<string>();
            if (Options.Count < 2) throw new ArgumentException("Multiple Choice needs at least 2 options.");
            var ci = new HashSet<int>(correctIndices ?? Enumerable.Empty<int>());
            if (ci.Count < 2) throw new ArgumentException("Multiple Choice should have 2 or more correct answers.");
            if (ci.Any(i => i < 1 || i > Options.Count)) throw new ArgumentException("Correct index out of range.");
            CorrectIndices = ci;
        }

        public override string Type => "Multiple Choice";

        public override void AskAndEvaluate(out bool isCorrect, out string studentAnswerString, out string correctAnswerString)
        {
            PrintHeader(this, ExamRuntimeContext.CurrentQuestionNumber, ExamRuntimeContext.TotalQuestions);
            for (int i = 0; i < Options.Count; i++)
                Console.WriteLine($"{i + 1}) {Options[i]}");

            Console.WriteLine("Enter the correct answer numbers separated by spaces or commas (example: 1 3 or 1,3):");
            var picks = InputHelper.ReadIntList($"Enter numbers from 1 to {Options.Count}: ", 1, Options.Count);

            var pickSet = new HashSet<int>(picks);
            isCorrect = pickSet.SetEquals(CorrectIndices);

            studentAnswerString = string.Join(", ", picks.OrderBy(x => x).Select(i => $"{i}) {Options[i - 1]}"));
            correctAnswerString = string.Join(", ", CorrectIndices.OrderBy(i => i).Select(i => $"{i}) {Options[i - 1]}"));
        }
    }

    // ====================== Storage ======================
    public static class QuestionBank
    {
        private static readonly List<Question> _all = new List<Question>();
        public static IReadOnlyList<Question> All => _all;

        public static void Add(Question q) => _all.Add(q);

        public static IEnumerable<Question> Filter(DifficultyLevel? difficulty = null)
        {
            if (difficulty == null) return _all;
            return _all.Where(q => q.Difficulty == difficulty.Value);
        }
    }

    // ====================== Exam Runtime & Records ======================
    public static class ExamRuntimeContext
    {
        public static int CurrentQuestionNumber { get; set; } = 0;
        public static int TotalQuestions { get; set; } = 0;
    }

    public class WrongAnswerRecord
    {
        public Question Question { get; set; } = default!;
        public string StudentAnswer { get; set; } = "";
        public string CorrectAnswer { get; set; } = "";
    }

    public class Exam
    {
        private readonly List<Question> _questions;
        public int ScoreEarned { get; private set; } = 0;
        public int ScorePossible { get; private set; } = 0;
        public List<WrongAnswerRecord> Wrong { get; } = new List<WrongAnswerRecord>();

        public Exam(IEnumerable<Question> questions)
        {
            _questions = questions.ToList();
            ScorePossible = _questions.Sum(q => q.Points);
        }

        public void Run()
        {
            Console.Clear();
            Console.WriteLine("=== Exam Started ===");
            ExamRuntimeContext.TotalQuestions = _questions.Count;

            var index = 0;
            foreach (var q in _questions)
            {
                index++;
                ExamRuntimeContext.CurrentQuestionNumber = index;

                q.AskAndEvaluate(out bool correct, out string studentAns, out string correctAns);

                if (correct)
                {
                    ScoreEarned += q.Points;
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("✔ Correct!");
                    Console.ResetColor();
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("✘ Incorrect.");
                    Console.ResetColor();

                    Console.WriteLine($"Correct answer: {correctAns}");
                    Wrong.Add(new WrongAnswerRecord
                    {
                        Question = q,
                        StudentAnswer = studentAns,
                        CorrectAnswer = correctAns
                    });
                }

                Console.WriteLine(new string('=', 60));
            }

            Console.WriteLine("\n=== Result ===");
            Console.WriteLine($"Total Score: {ScoreEarned} / {ScorePossible}");

            if (Wrong.Count == 0)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("Great! All answers are correct 🎉");
                Console.ResetColor();
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("\nWrong Answers:");
                Console.ResetColor();

                int i = 0;
                foreach (var w in Wrong)
                {
                    i++;
                    Console.WriteLine(new string('-', 60));
                    Console.WriteLine($"[{i}] ({w.Question.Type}) [{w.Question.Difficulty}] (+{w.Question.Points})");
                    Console.WriteLine(w.Question.Content);
                    Console.WriteLine($"Your Answer: {w.StudentAnswer}");
                    Console.WriteLine($"Correct: {w.CorrectAnswer}");
                }
            }

            Console.WriteLine("\nExam finished. Press any key to return to the main menu...");
            Console.ReadKey(true);
            Console.Clear();
        }
    }

    // ====================== Input Helpers ======================
    public static class InputHelper
    {
        public static int ReadInt(string prompt, Func<int, bool>? validator = null, string? errorMessage = null)
        {
            while (true)
            {
                Console.Write(prompt);
                var s = Console.ReadLine();
                if (int.TryParse(s, out int v))
                {
                    if (validator == null || validator(v)) return v;
                }
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(errorMessage ?? "Invalid value.");
                Console.ResetColor();
            }
        }

        public static string ReadRequired(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                var s = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(s)) return s.Trim();
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Text is required.");
                Console.ResetColor();
            }
        }

        public static List<int> ReadIntList(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                var line = Console.ReadLine() ?? "";
                var tokens = line.Replace(",", " ").Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var numbers = new List<int>();
                bool ok = true;

                foreach (var t in tokens)
                {
                    if (int.TryParse(t, out int n) && n >= min && n <= max)
                    {
                        numbers.Add(n);
                    }
                    else
                    {
                        ok = false;
                        break;
                    }
                }

                if (ok && numbers.Count > 0) return numbers;

                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Please enter valid numbers between {min} and {max}, separated by spaces or commas.");
                Console.ResetColor();
            }
        }

        public static DifficultyLevel ReadDifficultyStrict()
        {
            Console.WriteLine("Choose difficulty: 1) Easy  2) Hard");
            int d = ReadInt("Your choice: ", v => v == 1 || v == 2, "Choose 1 or 2.");
            return d == 1 ? DifficultyLevel.Easy : DifficultyLevel.Hard;
        }

        public static string ReadDifficultyMode()
        {
            Console.WriteLine("Difficulty level: 1) Easy  2) Hard  3) Mix");
            int d = ReadInt("Your choice: ", v => v >= 1 && v <= 3, "Choose 1, 2 or 3.");
            return d switch
            {
                1 => "easy",
                2 => "hard",
                _ => "mix"
            };
        }
    }

    // ====================== Program (Menus) ======================
    public static class Program
    {
        private static readonly Random _rng = new Random();

        public static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            while (true)
            {
                PrintMainMenu();
                int choice = InputHelper.ReadInt("Your choice: ", v => v is 0 or 1 or 2, "Choose 0, 1 or 2.");

                switch (choice)
                {
                    case 1:
                        TeacherMode();
                        break;
                    case 2:
                        StudentMode();
                        break;
                    case 0:
                        Console.WriteLine("Goodbye! 👋");
                        return;
                }
            }
        }

        private static void PrintMainMenu()
        {
            Console.WriteLine("==============================================");
            Console.WriteLine("           Exam System - Console App          ");
            Console.WriteLine("==============================================");
            Console.WriteLine("1) Teacher Mode (Add Questions)");
            Console.WriteLine("2) Student Mode (Start Exam)");
            Console.WriteLine("0) Exit");
        }

        private static void TeacherMode()
        {
            Console.Clear();
            Console.WriteLine("=== Teacher Mode ===");

            int count = InputHelper.ReadInt("How many questions to add? ", v => v > 0, "Enter a positive number.");

            for (int i = 1; i <= count; i++)
            {
                Console.WriteLine($"\n--- Adding Question {i}/{count} ---");
                Console.WriteLine("Question type: 1) True/False  2) Single Choice  3) Multiple Choice");
                int t = InputHelper.ReadInt("Your choice: ", v => v >= 1 && v <= 3, "Choose 1, 2 or 3.");

                var difficulty = InputHelper.ReadDifficultyStrict();
                string content = InputHelper.ReadRequired("Question content: ");
                int points = InputHelper.ReadInt("Points: ", v => v > 0, "Enter a positive number.");

                try
                {
                    if (t == 1)
                    {
                        int correct = InputHelper.ReadInt("Correct answer (1=True, 2=False): ",
                                                          v => v == 1 || v == 2, "Choose 1 or 2.");
                        var q = new TrueFalseQuestion(content, points, difficulty, correct);
                        QuestionBank.Add(q);
                    }
                    else if (t == 2)
                    {
                        int optCount = InputHelper.ReadInt("Number of options (>=2): ", v => v >= 2, "Minimum is 2.");
                        var options = new List<string>();
                        for (int k = 1; k <= optCount; k++)
                            options.Add(InputHelper.ReadRequired($"Option {k} text: "));

                        int correct = InputHelper.ReadInt($"Correct option number (1..{optCount}): ",
                                                          v => v >= 1 && v <= optCount, "Out of range.");
                        var q = new SingleChoiceQuestion(content, points, difficulty, options, correct);
                        QuestionBank.Add(q);
                    }
                    else
                    {
                        int optCount = InputHelper.ReadInt("Number of options (>=2): ", v => v >= 2, "Minimum is 2.");
                        var options = new List<string>();
                        for (int k = 1; k <= optCount; k++)
                            options.Add(InputHelper.ReadRequired($"Option {k} text: "));

                        Console.WriteLine("Enter correct answer numbers (two or more), separated by spaces/commas.");
                        var corrects = InputHelper.ReadIntList($"Choose from 1 to {optCount}: ", 1, optCount);
                        while (new HashSet<int>(corrects).Count < 2)
                        {
                            Console.ForegroundColor = ConsoleColor.Red;
                            Console.WriteLine("At least two correct answers are required.");
                            Console.ResetColor();
                            corrects = InputHelper.ReadIntList($"Choose from 1 to {optCount}: ", 1, optCount);
                        }

                        var q = new MultipleChoiceQuestion(content, points, difficulty, options, corrects);
                        QuestionBank.Add(q);
                    }

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("✔ Question added to the question bank.");
                    Console.ResetColor();
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"Failed to add question: {ex.Message}");
                    Console.ResetColor();
                    i--; // 
                }
            }

            Console.WriteLine($"\nTotal questions in the bank: {QuestionBank.All.Count}");
            Console.WriteLine("Press any key to return to the main menu...");
            Console.ReadKey(true);
            Console.Clear();
        }

        private static void StudentMode()
        {
            Console.Clear();
            Console.WriteLine("=== Student Mode ===");

            if (QuestionBank.All.Count == 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("No questions available yet. Please ask the teacher to add questions first.");
                Console.ResetColor();
                Console.WriteLine("Press any key to return...");
                Console.ReadKey(true);
                Console.Clear();
                return;
            }

            string mode = InputHelper.ReadDifficultyMode();
            int needed = InputHelper.ReadInt("Number of questions for the exam: ", v => v > 0, "Enter a positive number.");

            List<Question> pool;
            if (mode == "easy")
                pool = QuestionBank.Filter(DifficultyLevel.Easy).ToList();
            else if (mode == "hard")
                pool = QuestionBank.Filter(DifficultyLevel.Hard).ToList();
            else
                pool = QuestionBank.All.ToList();

            if (pool.Count < needed)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Not enough questions available ({pool.Count} only). Exam not started.");
                Console.ResetColor();
                Console.WriteLine("Press any key to return...");
                Console.ReadKey(true);
                Console.Clear();
                return;
            }


            var selected = pool.OrderBy(_ => _rng.Next()).Take(needed).ToList();

            var exam = new Exam(selected);
            exam.Run();
        }
    }
}