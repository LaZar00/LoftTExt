using System.Globalization;
using System.Numerics;
using System.Text;
using System.Xml.Linq;
using static Program;


class Program
{

    public struct CHARS
    {
        public byte iBYTE;
        public char iCHAR;
    }

    public struct TLINES
    {
        public ushort size_line;
        public byte[] byte_line;
        public string str_line;
    }

    public struct TTABLE
    {
        public int num_entries;
        public int[] offsets_entries;
        public List<TLINES> list_lines;
    }

    public static TTABLE ttable = new();
    public static List<CHARS> tchars = [];
    public static string[] fileTTXT = [];


    static void PrintHelp()
    {
        Console.WriteLine("Ravenloft: Strahd's Possesion & Ravenloft: Stone Prophet");
        Console.WriteLine("T Text File Exporter/Generator v1.1");
        Console.WriteLine("========================================================");
        Console.WriteLine("");
        Console.WriteLine("Usage:");
        Console.WriteLine("");
        Console.WriteLine("  lofttext <option> <filename>");
        Console.WriteLine("");
        Console.WriteLine("Options:");
        Console.WriteLine("  -e/-E: export T to text file");
        Console.WriteLine("  -g/-G: generate T from text file");
        Console.WriteLine("");
    }

    public static void LoadCHARS()
    {
        string[] fileCHARS;
        int iCounter = 1;
        CHARS tCHARS;

        fileCHARS = File.ReadAllLines("CHARS.TXT", Encoding.GetEncoding(1252));

        foreach (string line in fileCHARS) 
        {
            // We will check that we have some type of info
            if (line.Split('=').Length > 1)
            {
                if (line.Split('=')[1].Length == 1)
                {
                    tCHARS = new()
                    {
                        iBYTE = (byte)(Int32.Parse(line.Split('=')[0], NumberStyles.HexNumber)),
                        iCHAR = Convert.ToChar(line.Split('=')[1])
                    };

                    tchars.Add(tCHARS);
                }
                else
                {
                    Console.WriteLine("The BYTE: 0x" + Int32.Parse(line.Split('=')[0], NumberStyles.HexNumber).ToString("X2") +
                                      " of CHARS.TXT file has assigned an incorrect character.\n");
                }
            }
            else
            {
                Console.WriteLine("The line: " + iCounter.ToString() + " of CHARS.TXT file has incorrect format.\n");
            }

            iCounter++;
        }
    }

    static void ConvertByteLine2StrLine(ref TLINES tline)
    {
        int i, cIndex;
        byte bFind;
 
        tline.str_line = "";

        for (i = 0; i < tline.size_line; i++) 
        {
            bFind = tline.byte_line[i];
            cIndex = tchars.FindIndex(x => x.iBYTE == bFind);

            if (cIndex >= 0)
            {
                if (tchars[cIndex].iCHAR == '*')
                {
                    tline.str_line += '\n';
                }
                else if (tchars[cIndex].iCHAR == '%')
                {
                    tline.str_line += '\t';
                }
                else
                {
                    tline.str_line += tchars[cIndex].iCHAR;
                }                    
            }
            else
            {
                tline.str_line += "0x" + bFind.ToString("X2");
            }
        }
    }

    static void LoadT(string filename)
    {
        int i;
        TLINES tLINES;

        try
        {

            FileStream fileT = File.Open(filename, FileMode.Open);
            BinaryReader readT = new(fileT);

            ttable.num_entries = readT.ReadInt32();

            ttable.offsets_entries = new int[ttable.num_entries];
            ttable.list_lines = [];

            for (i = 0; i < ttable.num_entries; i++)
            {
                ttable.offsets_entries[i] = readT.ReadInt32();
            }

            for (i = 0; i < ttable.num_entries; i++)
            {
                readT.BaseStream.Position = ttable.offsets_entries[i];

                tLINES = new()
                {
                    size_line = readT.ReadUInt16()
                };

                tLINES.byte_line = readT.ReadBytes(tLINES.size_line);

                if (tLINES.size_line > 0)
                {
                    ConvertByteLine2StrLine(ref tLINES);
                }
                else
                {
                    tLINES.str_line = "EMPTY";
                }

                ttable.list_lines.Add(tLINES);
            }

            readT.Close();

        }
        catch (Exception e)
        {
            Console.Write(e.ToString());
        }
    }

    static void SaveT(string filename)
    {
        int i;

        try
        {
            MemoryStream memT = new();
            BinaryWriter writeT = new(memT);

            writeT.Write(ttable.num_entries);

            for (i = 0; i < ttable.offsets_entries.Length; i++) writeT.Write(ttable.offsets_entries[i]);

            for (i = 0; i < ttable.num_entries; i++)
            {
                writeT.Write(ttable.list_lines[i].size_line);

                if (ttable.list_lines[i].size_line != 0)
                {
                    writeT.Write(ttable.list_lines[i].byte_line);
                }                    
            }

            writeT.Close();

            File.WriteAllBytes(filename, [.. memT.ToArray()]);

        }
        catch (Exception e)
        {
            Console.Write(e.ToString());
        }
    }

    static void CalculateOffsets()
    {
        int i, iOffset;

        iOffset = 4 + (ttable.num_entries * 4);

        for (i = 0; i < ttable.num_entries; i++)
        {
            if (i == 0)
                ttable.offsets_entries[i] = iOffset;
            else
                ttable.offsets_entries[i] = ttable.offsets_entries[i - 1] + 
                                            2 + ttable.list_lines[i - 1].size_line;     // ushort + byte array length
        }
    }


    static void ConvertStrLine2ByteLine(TLINES tline)
    {
        int i, bIndex;
        char cFind;

        if (tline.str_line != "")
        {
            tline.byte_line = new byte[tline.str_line.Length];

            for (i = 0; i < tline.str_line.Length; i++)
            {
                cFind = tline.str_line[i];

                bIndex = tchars.FindIndex(x => x.iCHAR == cFind);

                if (bIndex >= 0)
                {
                    tline.byte_line[i] = tchars[bIndex].iBYTE;
                }
            }

            tline.size_line = (ushort)tline.byte_line.Length;
        }

        ttable.list_lines.Add(tline);
    }


    static void LoadTTXT(string filename)
    {
        
        TLINES tline;
        string strline;

        ttable.num_entries = 0;
        tline = new();

        try
        {
            // Read text T file
            fileTTXT = File.ReadAllLines(filename, Encoding.GetEncoding(1252));

            // Prepare list
            ttable.list_lines = [];

            // The generation is different to the export because we will have to
            // check when we have a new entry. Now we have in each of the lines carrier return
            // values, but those are for the same entry.
            // We know we have a new entry because in position 4 [0000:] there is a ':' char.
            foreach (string line in fileTTXT)
            {

                strline = line;

                // We check if we have some chars in the line. If not, it is
                // possible that this line is an empty line with carrier return
                if (line.Length == 0) tline.str_line += "*";
                else
                {
                    // We check if we have a new entry
                    if (line[4] == '|')
                    {
                        if (ttable.num_entries > 0)
                        {
                            // Now we convert the full string line to byte line
                            ConvertStrLine2ByteLine(tline);
                        }

                        tline = new();
                        ttable.num_entries += 1;
                        strline = line.Split('|')[1];

                        if (strline == "EMPTY")
                        {
                            tline.size_line = 0;
                            tline.str_line = "";
                        }
                        else
                        {
                            tline.str_line = strline;
                        }
                    }
                    else
                    {
                        tline.str_line += "*" + strline;
                    }
                }
            }

            // We convert the LAST full string line to byte line
            ConvertStrLine2ByteLine(tline);

            ttable.offsets_entries = new int[ttable.num_entries];
            CalculateOffsets();

        }
        catch (Exception e)
        {
            Console.Write(e.ToString());
        }
    }

    static void SaveTTXT(string filename)
    {
        int i;

        try
        {
            FileStream fileTXT = File.Open(filename, FileMode.Create);
            StreamWriter writeTTXT = new(fileTXT, Encoding.GetEncoding(1252));

            {
                for (i = 0; i < ttable.num_entries; i++)
                {
                    writeTTXT.WriteLine(i.ToString("0000") + "|" +
                                        ttable.list_lines[i].str_line);
                }
            }

            writeTTXT.Close();
        }
        catch (Exception e)
        {
            Console.Write(e.ToString());
        }
    }

    static void Main(string[] args)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        if (!File.Exists("CHARS.TXT"))
        {
            Console.WriteLine("The existance of the file CHARS.TXT is MANDATORY.\n");
            PrintHelp();
            return;
        }

        LoadCHARS();

        if (args.Length == 2)
        {
            // Check options
            if (File.Exists(args[1]))
            {
                switch (args[0].ToLower())
                {
                    case "-e":
                        LoadT(args[1]);
                        SaveTTXT(Path.GetFileNameWithoutExtension(args[1].ToUpper()) + ".TXT");
                        break;

                    case "-g":
                        if (Path.GetExtension(args[1]).ToUpper() != ".TXT")
                        {
                            Console.WriteLine("You must use a text file as input file for generating the T file.\n");
                            PrintHelp();
                            return;
                        }

                        LoadTTXT(args[1]);
                        SaveT(Path.GetFileNameWithoutExtension(args[1].ToUpper()) + "_NEW");
                        break;

                    default:
                        PrintHelp();
                        break;
                }
            }
            else
            {
                PrintHelp();
            }
        }
        else
        {
            PrintHelp();
        }
    }
}
