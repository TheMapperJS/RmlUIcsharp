using Raylib_cs;
using RmlUiSharp;

namespace RmlUiSharp.Samples.RaylibSample
{
    public static class Program
    {
        private const int WindowWidth = 1024;
        private const int WindowHeight = 768;

        public static void Main(string[] args)
        {
            bool smokeTest = Array.IndexOf(args, "--smoke-test") >= 0;
            if (smokeTest && RmlCore.Version != "6.3")
                throw new InvalidOperationException($"Expected RmlUi 6.3, loaded {RmlCore.Version}.");

            Raylib.InitWindow(WindowWidth, WindowHeight, "RmlUiSharp + raylib-cs");
            Raylib.SetTargetFPS(60);

            var renderInterface = new RaylibRenderInterface();

            // Callbacks must be registered before RmlContext.Create() (which calls
            // RmlUi_Initialise internally), or RmlUi has nothing to render/log with.
            RmlCore.SetRenderCallbacks(renderInterface.CreateCallbacks());
            RmlCore.SetSystemCallbacks(RaylibSystemInterface.CreateCallbacks());

            using var context = RmlContext.Create("main", WindowWidth, WindowHeight);

            string? fontPath = FindFont();
            if (fontPath == null || !RmlCore.LoadFontFace(fontPath, "sans-serif", isFallback: true))
                throw new InvalidOperationException("Could not load a UI font. See Assets/README.md.");

            if (smokeTest)
            {
                if (!RmlCore.LoadFontFace(fontPath, isFallback: false, weight: 400, faceIndex: 0))
                    throw new InvalidOperationException($"Unable to load '{fontPath}' with explicit face options.");
                if (!RmlCore.LoadFontFaceFromMemory(File.ReadAllBytes(fontPath), "smoke-memory-font",
                        italic: true, weight: 500, faceIndex: 0))
                    throw new InvalidOperationException($"Unable to load '{fontPath}' from memory.");
            }

            var demoRmlPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "demo.rml");
            using var document = System.IO.File.Exists(demoRmlPath)
                ? context.LoadDocument(demoRmlPath)
                : context.LoadDocumentFromMemory(FallbackRml, "sample://fallback");

            document.Show();

            int actionClicks = 0;
            for (int i = 1; i <= 6; i++)
            {
                var btn = document.GetElementById($"action-{i}");
                if (btn != null)
                {
                    int actionIndex = i; // capture loop variable
                    btn.OnClick += e =>
                    {
                        actionClicks++;
                        Console.WriteLine($"[Sample] Action {actionIndex} clicked (target={e.TargetId})");
                    };
                }
            }

            var chatSend = document.GetElementById("chat-send");
            if (chatSend != null)
            {
                chatSend.OnClick += e => Console.WriteLine("[Sample] Sent chat message");
            }

            const int smokeFrames = 12;
            int frame = 0;
            while (!Raylib.WindowShouldClose() && (!smokeTest || frame < smokeFrames))
            {
                if (smokeTest)
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();

                    if (frame == 1)
                        RmlCore.ReleaseFontResources();

                    if (frame == 2)
                    {
                        VerifyDemoLayout(document);
                        var button = document.GetElementById("action-1")
                            ?? throw new InvalidOperationException("The smoke-test document needs action-1.");
                        var position = button.AbsoluteOffset;
                        context.ProcessMouseMove((int)(position.X + button.OffsetWidth / 2),
                            (int)(position.Y + button.OffsetHeight / 2), 0);
                        context.ProcessMouseButtonDown(0, 0);
                        context.ProcessMouseButtonUp(0, 0);
                    }
                }
                else
                {
                    PumpInput(context);
                }

                if (Raylib.IsWindowResized())
                    context.Dimensions = (Raylib.GetScreenWidth(), Raylib.GetScreenHeight());

                context.Update();

                Raylib.BeginDrawing();
                Raylib.ClearBackground(Color.DarkGray);
                Raylib.BeginBlendMode(BlendMode.AlphaPremultiply);
                context.Render();
                Raylib.EndBlendMode();
                Raylib.EndDrawing();
                frame++;
            }

            document.Dispose();
            context.Dispose();
            RmlCore.Shutdown();
            renderInterface.UnloadAll();
            Raylib.CloseWindow();

            if (smokeTest)
            {
                if (frame != smokeFrames || actionClicks != 1)
                    throw new InvalidOperationException($"Smoke test rendered {frame} frames and received {actionClicks} clicks.");
                Console.WriteLine($"RmlUi 6.3 smoke test passed ({frame} frames, {actionClicks} click).");
            }
        }

        private static string? FindFont()
        {
            string packagedFont = Path.Combine(AppContext.BaseDirectory, "Assets", "font.ttf");
            if (File.Exists(packagedFont))
                return packagedFont;

            string[] systemFonts = OperatingSystem.IsWindows()
                ? [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf")]
                : ["/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
                   "/usr/share/fonts/truetype/liberation2/LiberationSans-Regular.ttf",
                   "/usr/share/fonts/truetype/noto/NotoSans-Regular.ttf"];
            return Array.Find(systemFonts, File.Exists);
        }

        private static void VerifyDemoLayout(RmlDocument document)
        {
            var bar = document.GetElementById("action-bar")
                ?? throw new InvalidOperationException("The smoke-test document needs an action bar.");
            var position = bar.AbsoluteOffset;
            var first = document.GetElementById("action-1")!;
            var last = document.GetElementById("action-6")!;
            float center = (first.AbsoluteOffset.X + last.AbsoluteOffset.X + last.ClientWidth) / 2;
            if (position.Y < WindowHeight / 2 || Math.Abs(center - WindowWidth / 2) > 2)
                throw new InvalidOperationException($"Action bar was not centered at the bottom: {position}, center {center}.");

            var inventory = document.GetElementById("inventory");
            if (inventory?.FirstChild?.FirstChild is not RmlElementText title
                || !Array.Exists(title.GetLines(), line => line.Text == "Inventory"))
                throw new InvalidOperationException("Inventory title did not produce a rendered line.");
        }

        private static void PumpInput(RmlContext context)
        {
            int mods = RmlKeyMap.GetModifierState();

            var mouse = Raylib.GetMousePosition();
            context.ProcessMouseMove((int)mouse.X, (int)mouse.Y, mods);

            for (int button = 0; button < 3; button++)
            {
                var rlButton = button switch
                {
                    0 => MouseButton.Left,
                    1 => MouseButton.Right,
                    _ => MouseButton.Middle,
                };
                if (Raylib.IsMouseButtonPressed(rlButton)) context.ProcessMouseButtonDown(button, mods);
                if (Raylib.IsMouseButtonReleased(rlButton)) context.ProcessMouseButtonUp(button, mods);
            }

            float wheel = Raylib.GetMouseWheelMove();
            if (wheel != 0) context.ProcessMouseWheel(-wheel, mods);

            // Keyboard: navigation/control keys via ProcessKeyDown/Up, printable text via
            // ProcessTextInput (RmlUi distinguishes the two, mirroring most UI toolkits).
            int key;
            while ((key = Raylib.GetKeyPressed()) != 0)
            {
                int id = RmlKeyMap.ToRmlKeyIdentifier((KeyboardKey)key);
                if (id != 0) context.ProcessKeyDown(id, mods);
            }

            int codepoint;
            while ((codepoint = Raylib.GetCharPressed()) != 0)
            {
                context.ProcessTextInput(char.ConvertFromUtf32(codepoint));
            }
        }

        private const string FallbackRml = """
            <rml>
            <head>
                <style>
                    body { width: 100%; height: 100%; background-color: #2b2b2bff; color: #ffffffff; font-family: sans-serif; font-size: 14px; }
                    .action-slot { width: 48px; height: 48px; background-color: #333; display: inline-block; margin: 4px; text-align: center; line-height: 48px; cursor: pointer; }
                    .action-slot:hover { background-color: #555; }
                </style>
            </head>
            <body>
                <div style="position: absolute; bottom: 20px; left: 50%; margin-left: -200px;">
                    <div class="action-slot" id="action-1">1</div>
                    <div class="action-slot" id="action-2">2</div>
                    <div class="action-slot" id="action-3">3</div>
                    <div class="action-slot" id="action-4">4</div>
                    <div class="action-slot" id="action-5">5</div>
                    <div class="action-slot" id="action-6">6</div>
                </div>
            </body>
            </rml>
            """;
    }
}
