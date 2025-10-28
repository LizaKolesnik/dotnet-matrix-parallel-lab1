using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace Lab1_MatrixProcessing
{
    internal class Program
    {
        // Умова для завдання 4б*
        private static readonly Predicate<int> Condition = x => x > 100;

        // Розмірності для експериментів (можете змінити)
        private static readonly int[] MatrixSizes = { 1000, 2000, 4000 };

        // Кількість потоків для експериментів (можете змінити)
        private static readonly int[] ThreadCounts = { 2, 4, 8 };

        // Кількість повторних прогонів кожної конфігурації для усереднення часу
        private const int Repeats = 3;

        // Файл куди збережемо результати в CSV для звіту
        private const string CsvPath = "lab1_results.csv";

        static void Main(string[] args)
        {
            Console.WriteLine("Лабораторна робота №1: Завдання 4б*");
            Console.WriteLine("Підрахунок елементів матриці за умовою з блоковим розподілом.");

            // Підготуємо CSV
            PrepareCsv(CsvPath);

            foreach (var size in MatrixSizes)
            {
                Console.WriteLine($"\n=== Експерименти для матриці {size}x{size} ===");

                // Ініціалізуємо матрицю з фіксованим seed для відтворюваності
                int seed = 12345; // за потреби міняйте
                MatrixProcessor processor = new MatrixProcessor(size, size, Condition, seed);

                // Однопотоковий еталон: кілька прогонів з усередненням
                long singleAvgMs;
                int singleResult;
                {
                    long sum = 0;
                    int result = -1;
                    // невеликий «прогрів»
                    processor.SingleThreadCount();
                    for (int r = 0; r < Repeats; r++)
                    {
                        var sw = Stopwatch.StartNew();
                        int tmp = processor.SingleThreadCount();
                        sw.Stop();
                        sum += sw.ElapsedMilliseconds;
                        if (result == -1) result = tmp;
                        else if (result != tmp)
                        {
                            Console.ForegroundColor = ConsoleColor.Red;
                            Console.WriteLine("ПОПЕРЕДЖЕННЯ: Різні результати між прогоном однопотокової версії!");
                            Console.ResetColor();
                        }
                    }
                    singleAvgMs = sum / Repeats;
                    singleResult = result;
                }

                Console.WriteLine($"Однопотоковий результат: {singleResult}");
                Console.WriteLine($"Середній час (однопот.): {singleAvgMs} мс");

                // Багатопотокові експерименти
                foreach (var threads in ThreadCounts)
                {
                    long multiAvgMs;
                    int multiResult;
                    {
                        long sum = 0;
                        int result = -1;
                        processor.MultiThreadCount(threads);
                        for (int r = 0; r < Repeats; r++)
                        {
                            var sw = Stopwatch.StartNew();
                            int tmp = processor.MultiThreadCount(threads);
                            sw.Stop();
                            sum += sw.ElapsedMilliseconds;
                            if (result == -1) result = tmp;
                            else if (result != tmp)
                            {
                                Console.ForegroundColor = ConsoleColor.Red;
                                Console.WriteLine("ПОПЕРЕДЖЕННЯ: Різні результати між прогонами багатопотокової версії!");
                                Console.ResetColor();
                            }
                        }
                        multiAvgMs = sum / Repeats;
                        multiResult = result;
                    }

                    double speedup = (double)singleAvgMs / Math.Max(1, multiAvgMs);

                    Console.WriteLine($"\n-- {threads} поток(и) --");
                    Console.WriteLine($"Результат: {multiResult}");
                    Console.WriteLine($"Середній час: {multiAvgMs} мс");
                    Console.WriteLine($"Прискорення (S = T_single / T_multi): {speedup:F2}x");

                    if (singleResult != multiResult)
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("ПОМИЛКА: Результати однопотокової та багатопотокової версій не збігаються!");
                        Console.ResetColor();
                    }

                    // Запишемо в CSV
                    AppendCsv(
                        CsvPath,
                        size,
                        threads,
                        singleAvgMs,
                        multiAvgMs,
                        speedup,
                        singleResult,
                        multiResult
                    );
                }
            }

            Console.WriteLine($"\nТестування завершено. Результати збережено у файл: {Path.GetFullPath(CsvPath)}");
        }

        private static void PrepareCsv(string path)
        {
            using var w = new StreamWriter(path, false);
            w.WriteLine("MatrixSize,Threads,T_single_ms,T_multi_ms,Speedup,SingleResult,MultiResult");
        }

        private static void AppendCsv(string path, int size, int threads, long tSingle, long tMulti, double speedup, int singleRes, int multiRes)
        {
            using var w = new StreamWriter(path, true);
            w.WriteLine(string.Join(",",
                size.ToString(CultureInfo.InvariantCulture),
                threads.ToString(CultureInfo.InvariantCulture),
                tSingle.ToString(CultureInfo.InvariantCulture),
                tMulti.ToString(CultureInfo.InvariantCulture),
                speedup.ToString("F4", CultureInfo.InvariantCulture),
                singleRes.ToString(CultureInfo.InvariantCulture),
                multiRes.ToString(CultureInfo.InvariantCulture)
            ));
        }
    }
}
