using ImGuiNET;
using NativeFileDialogSharp;
using SharpBoy_Advance;
using Silk.NET.Input;
using Silk.NET.OpenGL;
using Silk.NET.OpenGL.Extensions.ImGui;
using Silk.NET.Windowing;
using System;







namespace SharpBoy_Advance
{
   class Program
   {
        static CPU cpu;
        static MemoryBus bus;
        static void Main(string[] args) 
        {

            Imgui_Window();

            
        }
        static void Imgui_Window()
        {
            var options = WindowOptions.Default;
            options.Size = new Silk.NET.Maths.Vector2D<int>(720, 720);
            options.Title = "SharpBoy Advanced";

            // 2. Create the Window
            var window = Window.Create(options);
            int memoryScrollRow = 0;
            // Variables to hold our core objects
            GL gl = null;
            ImGuiController imGuiController = null;
            IInputContext inputContext = null;

            // 3. Hook up the core lifecycle events
            window.Load += () =>
            {
                gl = window.CreateOpenGL();
                inputContext = window.CreateInput();
                imGuiController = new ImGuiController(gl, window, inputContext);
            };
            byte[] loadedMemory = Array.Empty<byte>();
            bool showHexViewer = false;
            window.Render += (deltaSeconds) =>
            {
                imGuiController.Update((float)deltaSeconds);

                gl.ClearColor(0.1f, 0.1f, 0.1f, 1.0f);
                gl.Clear((uint)(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit));

                bool closeRequested = false; // 1. Create a flag

                // Draw the UI
                if (ImGui.BeginMainMenuBar())
                {
                    if (ImGui.BeginMenu("File"))
                    {
                        if (ImGui.MenuItem("Open ROM..."))
                        {
                            // The string "gba,bin,zip" acts as a filter so the user only sees relevant files.
                            // Omit it or pass null if you want to show all files.
                            DialogResult dialogResult = Dialog.FileOpen("gba,bin");
                            if (dialogResult.IsOk)
                            {
                                loadedMemory = File.ReadAllBytes(dialogResult.Path);
                                bus = new MemoryBus(loadedMemory);
                               
                                showHexViewer = true; // Auto-open the viewer
                                Console.WriteLine($"Loaded {loadedMemory.Length} bytes from {dialogResult.Path}");
                                bus.load_bios();
                                
                            }
                            else if (dialogResult.IsCancelled)
                            {
                                // The user clicked the "Cancel" button or closed the dialog
                                Console.WriteLine("CANCELED: No ROM was selected.");
                            }
                            else
                            {
                                // Something went wrong at the OS level
                                Console.WriteLine($"ERROR: {dialogResult.ErrorMessage}");
                            }
                        }
                        ImGui.Separator();

                        if (ImGui.MenuItem("Exit", "Alt+F4"))
                        {
                            closeRequested = true; // 2. Flag for closure, don't close yet!
                        }

                        ImGui.EndMenu();

                    }
                    if (ImGui.BeginMenu("Debug"))
                    {
                        if (ImGui.MenuItem("Show CPU Registers")) Console.WriteLine("CPU Registers clicked!");
                        ImGui.EndMenu();
                    }
                    ImGui.EndMainMenuBar();
                }

                // 2. Draw the Hex Viewer (if open and memory is loaded)
                string hexSearchInput = "0";
                // 2. Draw the Hex Viewer (if open and memory is loaded)
                if (showHexViewer && loadedMemory.Length > 0)
                {
                    ImGui.Begin("Memory Inspector", ref showHexViewer);


                    // --- NEW INPUT & SCROLL CONTROLS ---
                    // Increased buffer to 100 to prevent ImGui from choking if you type too fast
                    int totalRows = (int)Math.Ceiling(loadedMemory.Length / 16.0);
                    int visibleRows = 25;
                    int maxScroll = Math.Max(0, totalRows - visibleRows);

                    // 1. The Input & Button
                    bool enterPressed = ImGui.InputText("Address", ref hexSearchInput, 100,
                        ImGuiInputTextFlags.CharsHexadecimal | ImGuiInputTextFlags.EnterReturnsTrue);
                    ImGui.SameLine();
                    bool buttonClicked = ImGui.Button("Jump to Hex");

                    // 2. The Jump Logic
                    if (enterPressed || buttonClicked)
                    {
                        string cleanHex = hexSearchInput.Replace("\0", "").Trim();
                        if (cleanHex.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) cleanHex = cleanHex.Substring(2);

                        if (uint.TryParse(cleanHex, System.Globalization.NumberStyles.HexNumber, null, out uint targetAddress))
                        {
                            memoryScrollRow = (int)(targetAddress / 16);

                        }
                    }

                    // 3. The Mouse Wheel
                    if (ImGui.IsWindowHovered())
                    {
                        float wheel = ImGui.GetIO().MouseWheel;
                        if (wheel != 0) memoryScrollRow -= (int)(wheel * 3);
                    }

                    // 4. The Slider (Updates visually if the Jump changed the row)
                    ImGui.SliderInt("##Scroll", ref memoryScrollRow, 0, maxScroll, "Row %d");



                    ImGui.Separator();

                    // --- RENDER LOOP ---
                    int startRow = memoryScrollRow;

                    int endRow = Math.Min(startRow + visibleRows, totalRows);

                    for (int row = startRow; row < endRow; row++)
                    {
                        int byteOffset = row * 16;

                        // ADDRESS COLUMN (Bulletproof Color Approach)
                        ImGui.PushStyleColor(ImGuiCol.Text, new System.Numerics.Vector4(0.5f, 0.5f, 0.5f, 1.0f));
                        ImGui.TextUnformatted($"{byteOffset:X8}: ");
                        ImGui.PopStyleColor();

                        ImGui.SameLine();

                        string hexData = "";
                        string asciiData = "";

                        // DATA PREPARATION
                        for (int i = 0; i < 16; i++)
                        {
                            if (byteOffset + i < loadedMemory.Length)
                            {
                                byte b = loadedMemory[byteOffset + i];
                                hexData += b.ToString("X2") + " ";
                                asciiData += (b >= 32 && b <= 126) ? (char)b : '.';
                            }
                            else
                            {
                                hexData += "   ";
                            }
                        }

                        // HEX COLUMN (Safe)
                        ImGui.TextUnformatted(hexData);
                        ImGui.SameLine(ImGui.GetWindowWidth() - 150);

                        // ASCII COLUMN (Fixes the % format string crash!)
                        ImGui.PushStyleColor(ImGuiCol.Text, new System.Numerics.Vector4(0.4f, 0.8f, 0.4f, 1.0f));
                        ImGui.TextUnformatted(asciiData);
                        ImGui.PopStyleColor();
                    }

                    ImGui.End();
                }
                imGuiController.Render(); // 3. ImGui safely finishes drawing here

                // 4. NOW we can safely close the window because OpenGL is done
                if (closeRequested)
                {
                    window.Close();

                }
            };

            window.FramebufferResize += (newSize) =>
            {
                gl?.Viewport(newSize);
            };

            window.Closing += () =>
            {
                imGuiController?.Dispose();
                inputContext?.Dispose();
                gl?.Dispose();
            };

            // 4. Start the Application Loop (Blocks until closed)
            window.Run();
        }

   }

}
// 1. Configure the Window
