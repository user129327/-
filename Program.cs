using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json;

namespace SnakeGame
{
    // 添加Deepseek API响应类
    public class DeepseekResponse
    {
        [JsonProperty("choices")]
        public List<Choice> Choices { get; set; }
    }

    public class Choice
    {
        [JsonProperty("message")]
        public Message Message { get; set; }
    }

    public class Message
    {
        [JsonProperty("content")]
        public string Content { get; set; }
    }

    public class AIGameManager
    {
        private const string ApiKey = "sk-c876627521144efe820837c05a855077";
        private const string ApiUrl = "https://api.deepseek.com/v1/chat/completions";
        private static readonly HttpClient httpClient = new HttpClient();

        private string aiMessage = "";
        private int messageDisplayTime = 0;
        private int difficultyLevel = 1;
        private Random random = new Random();

        // 添加关卡变化追踪
        private int lastDifficultyLevel = 1;
        private int lastUpgradeScore = 0; // 记录上次升级时的分数


        public AIGameManager()
        {
            httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {ApiKey}");
        }

        // 获取AI提示
        public async Task<string> GetAITip(int score, int snakeLength, object headObj, object foodObj)
        {
            // 动态获取坐标
            dynamic head = headObj;
            dynamic food = foodObj;

            int headX = head.X;
            int headY = head.Y;
            int foodX = food.X;
            int foodY = food.Y;

            string prompt = $@"你是一个贪吃蛇游戏AI助手。当前游戏状态：
- 分数：{score}
- 蛇长度：{snakeLength}
- 蛇头位置：({headX}, {headY})
- 食物位置：({foodX}, {foodY})
- 当前难度：{difficultyLevel}/3

请给出一个简短的游戏提示或策略建议（不超过30字）：";

            return await CallDeepseekAPI(prompt);
        }

        // 获取NPC对话
        public async Task<string> GetNPCDialogue()
        {
            string[] prompts = {
                "你是一条贪吃蛇，请用蛇的视角说一句有趣的台词（不超过25字）",
                "作为游戏中的智慧食物，说一句鼓励玩家的话（不超过25字）",
                "用游戏向导的身份给玩家一个随机提示（不超过25字）"
            };

            string prompt = prompts[random.Next(prompts.Length)];
            return await CallDeepseekAPI(prompt);
        }

        // 获取关卡生成建议
        public async Task<string> GetLevelSuggestion(int score, int currentDifficulty)
        {
            string prompt = $@"当前游戏状态：
- 分数：{score}
- 难度等级：{currentDifficulty}

请为下一个关卡生成建议，格式为：难度调整[1-3]|建议描述
例如：2|增加蛇的移动速度
请确保难度调整在1-3之间，描述不超过40字：";

            return await CallDeepseekAPI(prompt);
        }

        public bool ShouldUpgrade(int currentScore)
        {
            // 检查是否应该升级
            int upgradeThreshold = 50; // 每50分升级一次

            // 如果当前分数达到升级阈值，并且比上次升级时的分数高出一个阈值
            if (currentScore >= lastUpgradeScore + upgradeThreshold && currentScore > 0)
            {
                lastUpgradeScore = currentScore;
                return true;
            }
            return false;
        }

        public void AutoUpgrade()
        {
            if (difficultyLevel < 3)
            {
                lastDifficultyLevel = difficultyLevel;
                difficultyLevel++;
                SetAIMessage($"自动升级: 难度{difficultyLevel} - 继续加油!");
            }
        }

        private async Task<string> CallDeepseekAPI(string prompt)
        {
            try
            {
                var requestBody = new
                {
                    model = "deepseek-chat",
                    messages = new[]
                    {
                        new
                        {
                            role = "user",
                            content = prompt
                        }
                    },
                    max_tokens = 100,
                    temperature = 0.7
                };

                var json = JsonConvert.SerializeObject(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync(ApiUrl, content);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var deepseekResponse = JsonConvert.DeserializeObject<DeepseekResponse>(responseContent);
                    return deepseekResponse.Choices[0].Message.Content.Trim();
                }
                else
                {
                    return GetFallbackResponse();
                }
            }
            catch (Exception)
            {
                return GetFallbackResponse();
            }
        }

        private string GetFallbackResponse()
        {
            string[] fallbackTips = {
                "保持移动，避开墙壁！",
                "尝试规划路径来吃到食物！",
                "小心不要撞到自己！",
                "长蛇需要更多空间移动！"
            };
            return fallbackTips[random.Next(fallbackTips.Length)];
        }

        public void SetAIMessage(string message)
        {
            aiMessage = message;
            messageDisplayTime = 100; // 显示100帧
        }

        public void Update()
        {
            if (messageDisplayTime > 0)
                messageDisplayTime--;
        }

        public string GetCurrentMessage() => aiMessage;
        public bool IsMessageDisplaying => messageDisplayTime > 0;
        public int DifficultyLevel => difficultyLevel;

        public void IncreaseDifficulty()
        {
            if (difficultyLevel < 3)
            {
                lastDifficultyLevel = difficultyLevel;
                difficultyLevel++;
            }
        }

        public void ProcessLevelSuggestion(string suggestion)
        {
            try
            {
                var parts = suggestion.Split('|');
                if (parts.Length == 2 && int.TryParse(parts[0].Trim(), out int newDifficulty))
                {
                    lastDifficultyLevel = difficultyLevel;
                    difficultyLevel = Math.Clamp(newDifficulty, 1, 3);

                    // 只有当难度真正改变时才显示消息
                    if (difficultyLevel != lastDifficultyLevel)
                    {
                        SetAIMessage($"关卡更新: 难度{difficultyLevel} - {parts[1].Trim()}");
                    }
                }
            }
            catch
            {
                // 如果解析失败，忽略建议
            }
        }

        // 检查难度是否发生了变化
        public bool HasDifficultyChanged()
        {
            return difficultyLevel != lastDifficultyLevel;
        }

        // 确认难度变化已处理
        public void ConfirmDifficultyChange()
        {
            lastDifficultyLevel = difficultyLevel;
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            Game game = new Game();
            game.Start();
        }
    }

    class Game
    {
        private const int Width = 40;
        private const int Height = 20;
        private const char BorderChar = '█';
        private const char SnakeChar = '■';
        private const char FoodChar = '●';
        private const char EmptyChar = ' ';

        private Snake snake;
        private Food food;
        private int score;
        private bool isGameOver;
        private Direction currentDirection;
        private Direction nextDirection;
        private Random random;

        // 添加AI管理器
        private AIGameManager aiManager;
        private int framesSinceLastAIInteraction;
        private const int AIInteractionInterval = 200;

        // 添加暂停状态
        private bool isPaused = false;
        private bool isWaitingForAIResponse = false;

        // 添加游戏机制变量，根据难度调整
        private int initialSnakeLength = 3;
        private int foodValue = 10; // 每个食物的基础分数

        // 颜色定义
        private ConsoleColor borderColor = ConsoleColor.Cyan;
        private ConsoleColor snakeColor = ConsoleColor.Green;
        private ConsoleColor foodColor = ConsoleColor.Red;
        private ConsoleColor scoreColor = ConsoleColor.Yellow;
        private ConsoleColor gameOverColor = ConsoleColor.Magenta;
        private ConsoleColor aiMessageColor = ConsoleColor.White;
        private ConsoleColor pauseColor = ConsoleColor.Yellow;
        private ConsoleColor levelUpColor = ConsoleColor.Magenta;

        public Game()
        {
            random = new Random();
            snake = new Snake(Width / 2, Height / 2, initialSnakeLength);
            food = new Food(0, 0);
            score = 0;
            isGameOver = false;
            currentDirection = Direction.Right;
            nextDirection = Direction.Right;
            aiManager = new AIGameManager();
            framesSinceLastAIInteraction = 0;
        }

        public void Start()
        {
            Console.Title = "AI增强版贪吃蛇游戏";
            Console.CursorVisible = false;
            Console.SetWindowSize(Width + 2, Height + 5);

            GenerateFood();

            // 初始AI欢迎消息
            _ = Task.Run(async () =>
            {
                var welcomeMsg = await aiManager.GetNPCDialogue();
                aiManager.SetAIMessage(welcomeMsg);
            });

            // 游戏主循环
            while (!isGameOver)
            {
                if (Console.KeyAvailable)
                {
                    HandleInput();
                }

                if (!isPaused)
                {
                    Update();
                }

                Draw();
                Thread.Sleep(GetGameSpeed());
            }

            GameOver();
        }

        private int GetGameSpeed()
        {
            // 根据难度调整游戏速度 - 难度越高速度越快
            return aiManager.DifficultyLevel switch
            {
                1 => 150, // 简单 - 较慢
                2 => 100, // 中等
                3 => 70,  // 困难 - 较快
                _ => 120
            };
        }

        private int GetFoodValue()
        {
            // 根据难度调整食物分数 - 难度越高分数越高
            return foodValue * aiManager.DifficultyLevel;
        }

        private void Update()
        {
            // 检查难度变化
            if (aiManager.HasDifficultyChanged())
            {
                ApplyDifficultyChanges();
                aiManager.ConfirmDifficultyChange();
            }

            // 检查是否应该自动升级
            if (aiManager.ShouldUpgrade(score))
            {
                aiManager.AutoUpgrade();
            }

            // 更新方向
            currentDirection = nextDirection;

            // 移动蛇
            snake.Move(currentDirection);

            // 检查是否吃到食物
            if (snake.Head.X == food.X && snake.Head.Y == food.Y)
            {
                int points = GetFoodValue();
                score += points;
                snake.Grow();
                GenerateFood();

                // 吃到食物时获取AI提示
                _ = Task.Run(async () =>
                {
                    var tip = await aiManager.GetAITip(score, snake.Body.Count, snake.Head, food);
                    aiManager.SetAIMessage(tip);
                });
            }

            // 更新AI管理器
            aiManager.Update();
            framesSinceLastAIInteraction++;

            // 随机AI交互
            if (framesSinceLastAIInteraction >= AIInteractionInterval && random.Next(100) < 10)
            {
                framesSinceLastAIInteraction = 0;
                _ = Task.Run(async () =>
                {
                    var dialogue = await aiManager.GetNPCDialogue();
                    aiManager.SetAIMessage(dialogue);
                });
            }

            // 检查游戏结束条件
            if (CheckCollision())
            {
                isGameOver = true;
            }
        }

        private void ApplyDifficultyChanges()
        {
            // 根据难度调整游戏机制
            switch (aiManager.DifficultyLevel)
            {
                case 1: // 简单
                    // 蛇移动较慢，食物分数较低
                    SetAIMessage("难度1: 新手模式 - 慢慢来，熟悉游戏!");
                    break;
                case 2: // 中等
                    // 蛇移动中等速度，食物分数中等
                    SetAIMessage("难度2: 进阶模式 - 速度加快，小心行事!");
                    break;
                case 3: // 困难
                    // 蛇移动快速，食物分数高
                    SetAIMessage("难度3: 专家模式 - 高速挑战，考验反应!");
                    break;
            }
        }

        private void SetAIMessage(string message)
        {
            aiManager.SetAIMessage(message);
        }

        private void Draw()
        {
            Console.SetCursorPosition(0, 0);

            // 绘制上边界和分数
            Console.ForegroundColor = borderColor;
            Console.WriteLine(new string(BorderChar, Width + 2));
            Console.Write(BorderChar);
            Console.ForegroundColor = scoreColor;

            // 显示暂停状态和难度信息
            string difficultyText = GetDifficultyText();
            if (isPaused)
            {
                if (isWaitingForAIResponse)
                {
                    Console.Write($" 分数: {score} {difficultyText} [等待AI响应...] ");
                }
                else
                {
                    Console.Write($" 分数: {score} {difficultyText} [游戏暂停] ");
                }
            }
            else
            {
                Console.Write($" 分数: {score} {difficultyText} ");
            }

            Console.ForegroundColor = borderColor;
            int textLength = 10 + score.ToString().Length + difficultyText.Length + (isPaused ? 10 : 0);
            int remainingSpace = Math.Max(0, Width - textLength);
            Console.WriteLine($"{new string(' ', remainingSpace)}{BorderChar}");
            Console.WriteLine(new string(BorderChar, Width + 2));

            // 绘制游戏区域
            for (int y = 0; y < Height; y++)
            {
                Console.ForegroundColor = borderColor;
                Console.Write(BorderChar);

                for (int x = 0; x < Width; x++)
                {
                    if (snake.Contains(x, y))
                    {
                        Console.ForegroundColor = snakeColor;
                        Console.Write(SnakeChar);
                    }
                    else if (food.X == x && food.Y == y)
                    {
                        Console.ForegroundColor = foodColor;
                        Console.Write(FoodChar);
                    }
                    else
                    {
                        Console.Write(EmptyChar);
                    }
                }

                Console.ForegroundColor = borderColor;
                Console.WriteLine(BorderChar);
            }

            // 绘制下边界
            Console.ForegroundColor = borderColor;
            Console.WriteLine(new string(BorderChar, Width + 2));

            // 绘制AI消息
            if (aiManager.IsMessageDisplaying)
            {
                Console.ForegroundColor = aiMessageColor;
                string message = aiManager.GetCurrentMessage();
                if (message.Length > Width)
                    message = message.Substring(0, Width - 3) + "...";
                Console.WriteLine($"AI: {message}");
            }
            else
            {
                Console.WriteLine(new string(' ', Width + 2));
            }

            // 绘制控制提示
            Console.ResetColor();
            if (isPaused)
            {
                Console.ForegroundColor = pauseColor;
                if (isWaitingForAIResponse)
                {
                    Console.WriteLine("正在获取AI提示，请稍候...");
                }
                else
                {
                    Console.WriteLine("游戏已暂停，按空格键继续游戏");
                }
            }
            else
            {
                Console.WriteLine("方向键控制 | ESC退出 | 空格键获取提示并暂停");
            }
        }

        private string GetDifficultyText()
        {
            return aiManager.DifficultyLevel switch
            {
                1 => "难度: 简单",
                2 => "难度: 中等",
                3 => "难度: 困难",
                _ => "难度: 未知"
            };
        }

        private void HandleInput()
        {
            ConsoleKey key = Console.ReadKey(true).Key;

            switch (key)
            {
                case ConsoleKey.UpArrow:
                    if (!isPaused && currentDirection != Direction.Down)
                        nextDirection = Direction.Up;
                    break;
                case ConsoleKey.DownArrow:
                    if (!isPaused && currentDirection != Direction.Up)
                        nextDirection = Direction.Down;
                    break;
                case ConsoleKey.LeftArrow:
                    if (!isPaused && currentDirection != Direction.Right)
                        nextDirection = Direction.Left;
                    break;
                case ConsoleKey.RightArrow:
                    if (!isPaused && currentDirection != Direction.Left)
                        nextDirection = Direction.Right;
                    break;
                case ConsoleKey.Spacebar:
                    if (!isPaused && !isWaitingForAIResponse)
                    {
                        // 暂停游戏并获取AI提示
                        isPaused = true;
                        isWaitingForAIResponse = true;

                        _ = Task.Run(async () =>
                        {
                            var tip = await aiManager.GetAITip(score, snake.Body.Count, snake.Head, food);
                            aiManager.SetAIMessage(tip);
                            isWaitingForAIResponse = false; // AI响应完成
                        });
                    }
                    else if (isPaused && !isWaitingForAIResponse)
                    {
                        // 恢复游戏
                        isPaused = false;
                    }
                    break;
                case ConsoleKey.Escape:
                    isGameOver = true;
                    break;
            }
        }

        private void GenerateFood()
        {
            int x, y;
            do
            {
                x = random.Next(0, Width);
                y = random.Next(0, Height);
            } while (snake.Contains(x, y));

            food = new Food(x, y);
        }

        private bool CheckCollision()
        {
            Position head = snake.Head;

            // 检查撞墙
            if (head.X < 0 || head.X >= Width || head.Y < 0 || head.Y >= Height)
                return true;

            // 检查撞到自己
            for (int i = 1; i < snake.Body.Count; i++)
            {
                if (head.X == snake.Body[i].X && head.Y == snake.Body[i].Y)
                    return true;
            }

            return false;
        }

        private void GameOver()
        {
            Console.Clear();
            Console.ForegroundColor = gameOverColor;
            Console.SetCursorPosition(Width / 2 - 5, Height / 2);
            Console.WriteLine("游戏结束!");
            Console.SetCursorPosition(Width / 2 - 5, Height / 2 + 1);
            Console.WriteLine($"最终分数: {score}");
            Console.SetCursorPosition(Width / 2 - 5, Height / 2 + 2);
            Console.WriteLine($"最终难度: {GetDifficultyText()}");
            Console.ResetColor();
            Console.SetCursorPosition(Width / 2 - 10, Height / 2 + 3);
            Console.WriteLine("按任意键退出...");
            Console.ReadKey();
        }
    }

    enum Direction
    {
        Up,
        Down,
        Left,
        Right
    }

    struct Position
    {
        public int X { get; set; }
        public int Y { get; set; }

        public Position(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    class Snake
    {
        public List<Position> Body { get; private set; }
        public Position Head => Body[0];

        public Snake(int startX, int startY, int initialLength = 3)
        {
            Body = new List<Position>();
            for (int i = 0; i < initialLength; i++)
            {
                Body.Add(new Position(startX - i, startY));
            }
        }

        public void Move(Direction direction)
        {
            // 保存当前蛇尾位置，用于可能的增长
            Position tail = Body[Body.Count - 1];

            // 移动身体（从尾部开始向前移动）
            for (int i = Body.Count - 1; i > 0; i--)
            {
                Body[i] = Body[i - 1];
            }

            // 移动头部
            Position newHead = Head;
            switch (direction)
            {
                case Direction.Up:
                    newHead.Y--;
                    break;
                case Direction.Down:
                    newHead.Y++;
                    break;
                case Direction.Left:
                    newHead.X--;
                    break;
                case Direction.Right:
                    newHead.X++;
                    break;
            }
            Body[0] = newHead;
        }

        public void Grow()
        {
            // 在蛇尾添加新的身体部分
            Body.Add(Body[Body.Count - 1]);
        }

        public bool Contains(int x, int y)
        {
            foreach (var position in Body)
            {
                if (position.X == x && position.Y == y)
                    return true;
            }
            return false;
        }
    }

    class Food
    {
        public int X { get; set; }
        public int Y { get; set; }

        public Food(int x, int y)
        {
            X = x;
            Y = y;
        }
    }
}