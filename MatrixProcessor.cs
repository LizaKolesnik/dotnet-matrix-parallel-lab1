using System;
using System.Collections.Generic;
using System.Threading;

public class MatrixProcessor
{
    private readonly int[,] _matrix;
    private readonly Predicate<int> _condition;
    private int _globalCount;
    private readonly object _lock = new object();

    // Список блоків для обробки
    private List<Block> _blocksToProcess;

    public MatrixProcessor(int rows, int cols, Predicate<int> condition, int? seed = null)
    {
        _condition = condition ?? throw new ArgumentNullException(nameof(condition));
        _matrix = new int[rows, cols];
        InitializeMatrix(seed);
    }

    private void InitializeMatrix(int? seed)
    {
        Random rand = seed.HasValue ? new Random(seed.Value) : new Random();
        for (int i = 0; i < _matrix.GetLength(0); i++)
        {
            for (int j = 0; j < _matrix.GetLength(1); j++)
            {
                // 0..200
                _matrix[i, j] = rand.Next(201);
            }
        }
    }

    public int SingleThreadCount()
    {
        int count = 0;
        int rows = _matrix.GetLength(0);
        int cols = _matrix.GetLength(1);
        for (int i = 0; i < rows; i++)
        {
            for (int j = 0; j < cols; j++)
            {
                if (_condition(_matrix[i, j]))
                {
                    count++;
                }
            }
        }
        return count;
    }

    private struct Block
    {
        public int StartRow { get; set; }
        public int EndRow { get; set; }
        public int StartCol { get; set; }
        public int EndCol { get; set; }
    }

    private sealed class WorkerArgs
    {
        public int ThreadIndex { get; init; }
        public int ThreadCount { get; init; }
    }

    private void ThreadWorker(object state)
    {
        var args = (WorkerArgs)state;
        int threadIndex = args.ThreadIndex;
        int threadCount = args.ThreadCount;

        int localCount = 0;

        for (int i = threadIndex; i < _blocksToProcess.Count; i += threadCount)
        {
            Block block = _blocksToProcess[i];

            for (int r = block.StartRow; r < block.EndRow; r++)
            {
                for (int c = block.StartCol; c < block.EndCol; c++)
                {
                    if (_condition(_matrix[r, c]))
                    {
                        localCount++;
                    }
                }
            }
        }

        lock (_lock)
        {
            _globalCount += localCount;
        }
    }

    public int MultiThreadCount(int threadCount)
    {
        if (threadCount < 1)
            throw new ArgumentException("Кількість потоків має бути > 0.");

        _globalCount = 0;

        int rows = _matrix.GetLength(0);
        int cols = _matrix.GetLength(1);

        // Формуємо сітку блоків
        int numBlocksPerDim = (int)Math.Ceiling(Math.Sqrt(threadCount));
        if (numBlocksPerDim <= 0) numBlocksPerDim = 1;


        int baseBlockRows = rows / numBlocksPerDim;
        int baseBlockCols = cols / numBlocksPerDim;

        _blocksToProcess = new List<Block>(numBlocksPerDim * numBlocksPerDim);

        for (int i = 0; i < numBlocksPerDim; i++)
        {
            for (int j = 0; j < numBlocksPerDim; j++)
            {
                int startRow = i * baseBlockRows;
                int endRow = (i == numBlocksPerDim - 1) ? rows : (i + 1) * baseBlockRows;

                int startCol = j * baseBlockCols;
                int endCol = (j == numBlocksPerDim - 1) ? cols : (j + 1) * baseBlockCols;

                _blocksToProcess.Add(new Block
                {
                    StartRow = startRow,
                    EndRow = endRow,
                    StartCol = startCol,
                    EndCol = endCol
                });
            }
        }

        // Запускаємо потоки
        List<Thread> threads = new List<Thread>(threadCount);
        for (int i = 0; i < threadCount; i++)
        {
            Thread t = new Thread(ThreadWorker);
            threads.Add(t);
            t.Start(new WorkerArgs { ThreadIndex = i, ThreadCount = threadCount });
        }

        // Очікуємо завершення
        foreach (Thread t in threads)
        {
            t.Join();
        }

        return _globalCount;
    }
}