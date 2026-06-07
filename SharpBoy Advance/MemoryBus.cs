using NativeFileDialogSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;

namespace SharpBoy_Advance
{
    public class MemoryBus
    {
        public static byte[] GamePak;
        private static byte[] bios = new byte[0x4000];
        private static byte[] iwram = new byte[0x8000];
        private static byte[] eram = new byte[0x4000];
        public static byte[] vram = new byte[0x18000];
        public static byte[] oam = new byte[0x400];
        public static byte[] palette = new byte[0x400];
        public static byte[] io = new byte[0x3FF];

        public enum Access
        {
            NonSequential,
            Sequential
        }
        public MemoryBus(byte[] loaded_data)
        {
            GamePak = loaded_data;
        }
        public void show()
        {
            Console.WriteLine($"{GamePak.Length}");
        }

        public void load_bios()
        {
            string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            string biosFolderPath = Path.Combine(baseDirectory, @"bios\bios.bin");
            if (File.Exists(biosFolderPath)) 
            {
                Console.WriteLine($"BIOS file found at: {biosFolderPath}");
                bios = File.ReadAllBytes(biosFolderPath);
                Console.WriteLine(bios.Length);
            }
            else
            {
                Console.WriteLine($"Error: BIOS file not found at {biosFolderPath}");
                
            }
        }
        public ushort Read16(uint address)
        {
            address &= 0xFFFFFFFE; // Ensure address is even
            uint region = address >>24;
            switch (region)
            {
                case 0x0: // BIOS
                    return (ushort)(bios[address] | (bios[address + 1] << 8));
                case 0x2: // Game Pak ROM
                case 0x8:
                    return (ushort)(GamePak[address - 0x08000000] | (GamePak[address - 0x08000000 + 1] << 8));
                case 0x4: // Work RAM
                    return (ushort)(iwram[address - 0x02000000] | (iwram[address - 0x02000000 + 1] << 8));
                case 0x5: // External RAM
                    return (ushort)(eram[address - 0x0E000000] | (eram[address - 0x0E000000 + 1] << 8));
                case 0x6: // Video RAM
                    return (ushort)(vram[address - 0x06000000] | (vram[address - 0x06000000 + 1] << 8));
                case 0x7: // OAM
                    return (ushort)(oam[address - 0x07000000] | (oam[address - 0x07000000 + 1] << 8));
                case 0x8: // I/O Registers
                    return (ushort)(io[address - 0x4000000] | (io[address - 0x4000000 + 1] << 8));
                default:
                    Console.WriteLine($"Invalid memory read at address {address:X}");
                    return 0;
            }
        }
    }
}
