using Core.Conversion;
using System.Text;

var sb = new StringBuilder();
Console.WriteLine("Enter C# class definition (end with empty line):");
while (true)
{
    var line = Console.ReadLine();
    if (line == null || line.Length == 0)
    {
        break;  // empty line ends input
    }
    sb.AppendLine(line);
}

var converter = new Converter();
var tsOutput = converter.Convert(sb.ToString(), new Options(true, true));
Console.WriteLine("Typescript Output: \n" + tsOutput.ToString());
Console.WriteLine();
Console.WriteLine("Press any key to exit…");
Console.ReadKey(true);