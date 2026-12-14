using NNNES.Emulator.Proxy;
using OpenTK.Graphics.OpenGL;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace NNNES.Emulator.Forms
{
    public partial class CompactFrame : UserControl
    {
        private const int FrameWidth = 32;
        private const int FrameHeight = 30;

        private Nes _nes;
        private int _frameTexture;
        private int _vao;
        private int _shaderProgram;

        public CompactFrame()
        {
            InitializeComponent();
            glControl1.Load += GlControlLoad;
            glControl1.Paint += GlControlPaint;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Nes Nes
        {
            get => _nes;
            set
            {
                _nes = value;
                glControl1.Invalidate();
            }
        }

        public void UpdateFrame()
        {
            if (IsDisposed || !IsHandleCreated)
                return;
            if (InvokeRequired)
            {
                BeginInvoke((Action)UpdateFrame);
                return;
            }
            glControl1.Invalidate();
        }

        private void GlControlLoad(object sender, EventArgs e)
        {
            if (DesignMode)
                return;

            glControl1.MakeCurrent();
            InitializeFrameRenderer();
        }

        private void GlControlPaint(object sender, PaintEventArgs e)
        {
            if (DesignMode || _nes == null || _shaderProgram == 0)
                return;

            var compactFrame = _nes.GetCompactFramePtr();
            if (compactFrame == IntPtr.Zero)
                return;

            var rawCells = new int[FrameWidth * FrameHeight];
            Marshal.Copy(compactFrame, rawCells, 0, rawCells.Length);

            var pixels = new byte[rawCells.Length * 4];
            for (var i = 0; i < rawCells.Length; i++)
            {
                var cell = unchecked((uint)rawCells[i]);
                if (cell >= 0x100 && cell <= 0x13F)
                {
                    pixels[i * 4] = (byte)((cell & 0x3F) * 255 / 0x3F);
                }
                else
                {
                    pixels[i * 4 + 2] = (byte)(cell <= 0xFF ? cell : 0);
                }
                pixels[i * 4 + 3] = 0xFF;
            }

            glControl1.MakeCurrent();
            GL.Viewport(0, 0, glControl1.ClientSize.Width, glControl1.ClientSize.Height);
            GL.PixelStore(PixelStoreParameter.UnpackAlignment, 1);
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, _frameTexture);

            var pinnedPixels = GCHandle.Alloc(pixels, GCHandleType.Pinned);
            try
            {
                GL.TexSubImage2D(
                    TextureTarget.Texture2D, 0, 0, 0,
                    FrameWidth, FrameHeight, PixelFormat.Rgba, PixelType.UnsignedByte,
                    pinnedPixels.AddrOfPinnedObject());
            }
            finally
            {
                pinnedPixels.Free();
            }

            GL.Clear(ClearBufferMask.ColorBufferBit);
            GL.UseProgram(_shaderProgram);
            GL.BindVertexArray(_vao);
            GL.DrawArrays(PrimitiveType.Triangles, 0, 3);
            glControl1.SwapBuffers();
        }

        private static int CompileShader(ShaderType type, string source)
        {
            var shader = GL.CreateShader(type);
            GL.ShaderSource(shader, source);
            GL.CompileShader(shader);

            if (GL.GetShaderInfoLog(shader) is { Length: > 0 } log)
                throw new InvalidOperationException($"Shader compilation failed: {log}");

            return shader;
        }

        private void InitializeFrameRenderer()
        {
            const string vertexSource = """
                #version 330 core
                out vec2 uv;
                void main()
                {
                    vec2 position = vec2((gl_VertexID == 1) ? 3.0 : -1.0,
                                         (gl_VertexID == 2) ? 3.0 : -1.0);
                    gl_Position = vec4(position, 0.0, 1.0);
                    uv = (position + 1.0) * 0.5;
                }
                """;

            const string fragmentSource = """
                #version 330 core
                uniform sampler2D frameTexture;
                in vec2 uv;
                out vec4 color;
                void main()
                {
                    color = texture(frameTexture, vec2(uv.x, 1.0 - uv.y));
                }
                """;

            var vertexShader = CompileShader(ShaderType.VertexShader, vertexSource);
            var fragmentShader = CompileShader(ShaderType.FragmentShader, fragmentSource);

            _shaderProgram = GL.CreateProgram();
            GL.AttachShader(_shaderProgram, vertexShader);
            GL.AttachShader(_shaderProgram, fragmentShader);
            GL.LinkProgram(_shaderProgram);

            var linkLog = GL.GetProgramInfoLog(_shaderProgram);
            if (!string.IsNullOrWhiteSpace(linkLog))
                throw new InvalidOperationException($"Shader link failed: {linkLog}");

            GL.DeleteShader(vertexShader);
            GL.DeleteShader(fragmentShader);

            _vao = GL.GenVertexArray();
            GL.BindVertexArray(_vao);

            _frameTexture = GL.GenTexture();
            GL.BindTexture(TextureTarget.Texture2D, _frameTexture);
            GL.TexImage2D(
                TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba8,
                FrameWidth, FrameHeight, 0, PixelFormat.Rgba, PixelType.UnsignedByte,
                IntPtr.Zero);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);

            GL.UseProgram(_shaderProgram);
            GL.Uniform1(GL.GetUniformLocation(_shaderProgram, "frameTexture"), 0);
        }
    }
}
