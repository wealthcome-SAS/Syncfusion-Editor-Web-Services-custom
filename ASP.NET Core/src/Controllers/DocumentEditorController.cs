using System;
using Microsoft.AspNetCore.Mvc;
using System.IO;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Syncfusion.EJ2.DocumentEditor;
using WDocument = Syncfusion.DocIO.DLS.WordDocument;
using SkiaSharp;
using BitMiracle.LibTiff.Classic;

namespace SyncfusionDocument.Controllers
{
    [Route("api/[controller]")]
    [EnableCors("AllowAllOrigins")]
    public class DocumentEditorController : Controller
    {
        [AcceptVerbs("Post")]
        [HttpPost]
        [Route("LoadString")]
        public string LoadString([FromBody]InputParameter data)
        {
            Syncfusion.EJ2.DocumentEditor.WordDocument document = Syncfusion.EJ2.DocumentEditor.WordDocument.LoadString(data.content, FormatType.Html);
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(document);
            document.Dispose();
            return json;
        }

        public class InputParameter
        {
            public string content { get; set; }
        }

        [AcceptVerbs("Post")]
        [HttpPost]
        [Route("Import")]
        public string Import(IFormCollection data)
        {
            try 
            {
                if (data.Files.Count == 0)
                    return null;
                    
                using (var stream = new MemoryStream())
                {
                    IFormFile file = data.Files[0];
                    int index = file.FileName.LastIndexOf('.');
                    string type = index > -1 && index < file.FileName.Length - 1 ?
                        file.FileName.Substring(index) : ".docx";
                        
                    file.CopyTo(stream);
                    stream.Position = 0;

                    // Log file info for debugging (no file name: it can carry client data)
                    Console.WriteLine($"File length: {stream.Length}");
                    Console.WriteLine($"File type: {type}");

                    WordDocument.MetafileImageParsed += OnMetafileImageParsed;
                    WordDocument document = null;
                    
                    try 
                    {
                        document = WordDocument.Load(stream, GetFormatType(type.ToLower()));
                        string json = Newtonsoft.Json.JsonConvert.SerializeObject(document);
                        return json;
                    }
                    finally 
                    {
                        WordDocument.MetafileImageParsed -= OnMetafileImageParsed;
                        document?.Dispose();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing document: {ex}");
                throw;
            }
        }

        //Converts Metafile to raster image.
        private static void OnMetafileImageParsed(object sender, MetafileImageParsedEventArgs args)
        {
            if (args.IsMetafile)
            {
            //MetaFile image conversion(EMF and WMF)
            //You can write your own method definition for converting metafile to raster image using any third-party image converter.
            args.ImageStream = ConvertMetafileToRasterImage(args.MetafileStream);
            }
            else
            {
            //TIFF image conversion
            args.ImageStream = TiffToPNG(args.MetafileStream);

            }
        }

        // Converting Tiff to Png image using Bitmiracle https://www.nuget.org/packages/BitMiracle.LibTiff.NET
       private static MemoryStream TiffToPNG(Stream tiffStream)
        {
            MemoryStream imageStream = new MemoryStream();
            using (Tiff tif = Tiff.ClientOpen("in-memory", "r", tiffStream, new TiffStream()))
            {
            // Find the width and height of the image
            FieldValue[] value = tif.GetField(BitMiracle.LibTiff.Classic.TiffTag.IMAGEWIDTH);
            int width = value[0].ToInt();

            value = tif.GetField(BitMiracle.LibTiff.Classic.TiffTag.IMAGELENGTH);
            int height = value[0].ToInt();

            // Read the image into the memory buffer
            int[] raster = new int[height * width];
            if (!tif.ReadRGBAImage(width, height, raster))
            {
                throw new Exception("Could not read image");
            }

            // Create a bitmap image using SkiaSharp.
            using (SKBitmap sKBitmap = new SKBitmap(width, height, SKImageInfo.PlatformColorType, SKAlphaType.Premul))
            {
                // Convert a RGBA value to byte array.
                byte[] bitmapData = new byte[sKBitmap.RowBytes * sKBitmap.Height];
                for (int y = 0; y < sKBitmap.Height; y++)
                {
                    int rasterOffset = y * sKBitmap.Width;
                    int bitsOffset = (sKBitmap.Height - y - 1) * sKBitmap.RowBytes;

                    for (int x = 0; x < sKBitmap.Width; x++)
                    {
                        int rgba = raster[rasterOffset++];
                        bitmapData[bitsOffset++] = (byte)((rgba >> 16) & 0xff);
                        bitmapData[bitsOffset++] = (byte)((rgba >> 8) & 0xff);
                        bitmapData[bitsOffset++] = (byte)(rgba & 0xff);
                        bitmapData[bitsOffset++] = (byte)((rgba >> 24) & 0xff);
                    }
                }

                // Convert a byte array to SKColor array.
                SKColor[] sKColor = new SKColor[bitmapData.Length / 4];
                int index = 0;
                for (int i = 0; i < bitmapData.Length; i++)
                {
                    sKColor[index] = new SKColor(bitmapData[i + 2], bitmapData[i + 1], bitmapData[i], bitmapData[i + 3]);
                    i += 3;
                    index += 1;
                }

                // Set the SKColor array to SKBitmap.
                sKBitmap.Pixels = sKColor;

                // Save the SKBitmap to PNG image stream.
                sKBitmap.Encode(SKEncodedImageFormat.Png, 100).SaveTo(imageStream);
                imageStream.Flush();
            }
            }
            return imageStream;
        }

       private static Stream ConvertMetafileToRasterImage(Stream ImageStream)
        {
            //Here we are loading a default raster image as fallback.
            Stream imgStream = GetManifestResourceStream("ImageNotFound.jpg");
            return imgStream;
            //To do : Write your own logic for converting metafile to raster image using any third-party image converter(Syncfusion doesn't provide any image converter).
        }

        private static Stream GetManifestResourceStream(string fileName)
        {
            System.Reflection.Assembly execAssembly = typeof(WDocument).Assembly;
            string[] resourceNames = execAssembly.GetManifestResourceNames();
            foreach (string resourceName in resourceNames)
            {
                if (resourceName.EndsWith("." + fileName))
                {
                    fileName = resourceName;
                    break;
                }
            }
            return execAssembly.GetManifestResourceStream(fileName);
        }

        public class CustomParameter
        {
            public string content { get; set; }
            public string type { get; set; }
        }

        [AcceptVerbs("Post")]
        [HttpPost]
        [Route("SystemClipboard")]
        public string SystemClipboard([FromBody]CustomParameter param)
        {
            if (param.content != null && param.content != "")
            {
                try
                {
                    //Hooks MetafileImageParsed event.
                    WordDocument.MetafileImageParsed += OnMetafileImageParsed;
                    WordDocument document = WordDocument.LoadString(param.content, GetFormatType(param.type.ToLower()));
                    //Unhooks MetafileImageParsed event.
                    WordDocument.MetafileImageParsed -= OnMetafileImageParsed;
                    string json = Newtonsoft.Json.JsonConvert.SerializeObject(document);
                    document.Dispose();
                    return json;
                }
                catch (Exception)
                {
                    return "";
                }
            }
            return "";
        }

        public class CustomRestrictParameter
        {
            public string passwordBase64 { get; set; }
            public string saltBase64 { get; set; }
            public int spinCount { get; set; }
        }
        [AcceptVerbs("Post")]
        [HttpPost]
        [Route("RestrictEditing")]
        public string[] RestrictEditing([FromBody]CustomRestrictParameter param)
        {
            if (param.passwordBase64 == "" && param.passwordBase64 == null)
                return null;
            return WordDocument.ComputeHash(param.passwordBase64, param.saltBase64, param.spinCount);
        }

        internal static FormatType GetFormatType(string format)
        {
            if (string.IsNullOrEmpty(format))
                throw new NotSupportedException("EJ2 DocumentEditor does not support this file format.");
            switch (format.ToLower())
            {
                case ".dotx":
                case ".docx":
                case ".docm":
                case ".dotm":
                    return FormatType.Docx;
                case ".dot":
                case ".doc":
                    return FormatType.Doc;
                case ".rtf":
                    return FormatType.Rtf;
                case ".txt":
                    return FormatType.Txt;
                case ".xml":
                    return FormatType.WordML;
                case ".html":
                    return FormatType.Html;
                default:
                    throw new NotSupportedException("EJ2 DocumentEditor does not support this file format.");
            }
        }
    }
}
