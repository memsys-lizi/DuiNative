using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using DuiNative.Native;
using UnityEngine;
using UnityEngine.Rendering;

namespace DuiNative.Host.Unity;

internal sealed class UnityDrawDataRenderer : IDisposable
{
    private readonly DuiNativeContext _context;
    private readonly CommandBuffer _commands = new CommandBuffer { name = "DuiNative" };
    private readonly Material _material;
    private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
    private readonly List<MeshBuffer> _meshes = new List<MeshBuffer>();
    private readonly HashSet<Camera> _attachedCameras = new HashSet<Camera>();
    private Texture2D? _fontTexture;

    public UnityDrawDataRenderer(DuiNativeContext context)
    {
        _context = context;
        var shader = Shader.Find("UI/Default");
        if (shader == null)
        {
            throw new InvalidOperationException("Unity built-in UI shader was not found.");
        }

        _material = new Material(shader);
        EnsureFontTexture();
        Camera.onPreCull += OnCameraPreCull;
    }

    public void Update(float width, float height)
    {
        EnsureMeshCount(_context.DrawListCount);
        _commands.Clear();
        _commands.SetViewProjectionMatrices(
            Matrix4x4.identity,
            Matrix4x4.Ortho(0, width, height, 0, -1, 1));
        for (var listIndex = 0; listIndex < _context.DrawListCount; listIndex++)
        {
            var drawList = _context.GetDrawList(listIndex);
            var mesh = _meshes[listIndex];
            mesh.Update(drawList);
            for (var commandIndex = 0; commandIndex < drawList.CommandCount; commandIndex++)
            {
                var command = drawList.GetCommand(commandIndex);
                if (command.HasUserCallback != 0 || command.ElementCount == 0)
                {
                    continue;
                }

                _commands.EnableScissorRect(new Rect(
                    command.ClipX,
                    height - command.ClipW,
                    Math.Max(0, command.ClipZ - command.ClipX),
                    Math.Max(0, command.ClipW - command.ClipY)));
                _commands.DrawMesh(
                    mesh.Mesh,
                    Matrix4x4.identity,
                    _material,
                    commandIndex,
                    -1,
                    _properties);
                _commands.DisableScissorRect();
            }
        }
    }

    public void Clear()
    {
        _commands.Clear();
    }

    public void Dispose()
    {
        Camera.onPreCull -= OnCameraPreCull;
        foreach (var camera in _attachedCameras)
        {
            if (camera != null)
            {
                camera.RemoveCommandBuffer(CameraEvent.AfterEverything, _commands);
            }
        }

        _commands.Dispose();
    }

    private void OnCameraPreCull(Camera camera)
    {
        if (_attachedCameras.Add(camera))
        {
            camera.AddCommandBuffer(CameraEvent.AfterEverything, _commands);
        }
    }

    private void EnsureFontTexture()
    {
        if (_fontTexture != null)
        {
            return;
        }

        var atlas = _context.GetFontAtlas();
        var bytes = new byte[checked(atlas.Width * atlas.Height * atlas.BytesPerPixel)];
        Marshal.Copy(atlas.Pixels, bytes, 0, bytes.Length);
        _fontTexture = new Texture2D(atlas.Width, atlas.Height, TextureFormat.RGBA32, false, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        _fontTexture.LoadRawTextureData(bytes);
        _fontTexture.Apply(false, true);
        _material.mainTexture = _fontTexture;
        _context.SetFontTexture(1);
    }

    private void EnsureMeshCount(int count)
    {
        while (_meshes.Count < count)
        {
            _meshes.Add(new MeshBuffer(_meshes.Count));
        }
    }

    private sealed class MeshBuffer
    {
        private Vector3[] _positions = Array.Empty<Vector3>();
        private Vector2[] _uv = Array.Empty<Vector2>();
        private Color32[] _colors = Array.Empty<Color32>();
        private int[] _indices = Array.Empty<int>();

        public MeshBuffer(int index)
        {
            Mesh = new Mesh { name = "DuiNative Draw List " + index };
            Mesh.MarkDynamic();
        }

        public Mesh Mesh { get; }

        public void Update(DuiNativeDrawList drawList)
        {
            Ensure(ref _positions, drawList.VertexCount);
            Ensure(ref _uv, drawList.VertexCount);
            Ensure(ref _colors, drawList.VertexCount);
            Ensure(ref _indices, drawList.IndexCount);
            var vertexSize = Marshal.SizeOf(typeof(DuiNativeDrawVertex));
            for (var index = 0; index < drawList.VertexCount; index++)
            {
                var vertex = (DuiNativeDrawVertex)Marshal.PtrToStructure(
                    IntPtr.Add(drawList.Vertices, index * vertexSize),
                    typeof(DuiNativeDrawVertex));
                _positions[index] = new Vector3(vertex.PositionX, vertex.PositionY, 0);
                _uv[index] = new Vector2(vertex.UvX, vertex.UvY);
                var color = vertex.Color;
                _colors[index] = new Color32(
                    (byte)(color & 0xff),
                    (byte)((color >> 8) & 0xff),
                    (byte)((color >> 16) & 0xff),
                    (byte)((color >> 24) & 0xff));
            }

            if (drawList.IndexSize == 2)
            {
                for (var index = 0; index < drawList.IndexCount; index++)
                {
                    _indices[index] = unchecked((ushort)Marshal.ReadInt16(drawList.Indices, index * 2));
                }
            }
            else
            {
                Marshal.Copy(drawList.Indices, _indices, 0, drawList.IndexCount);
            }

            Mesh.Clear(false);
            Mesh.vertices = Slice(_positions, drawList.VertexCount);
            Mesh.uv = Slice(_uv, drawList.VertexCount);
            Mesh.colors32 = Slice(_colors, drawList.VertexCount);
            Mesh.subMeshCount = drawList.CommandCount;
            for (var commandIndex = 0; commandIndex < drawList.CommandCount; commandIndex++)
            {
                var command = drawList.GetCommand(commandIndex);
                Mesh.SetIndices(
                    _indices,
                    checked((int)command.IndexOffset),
                    checked((int)command.ElementCount),
                    MeshTopology.Triangles,
                    commandIndex,
                    false,
                    checked((int)command.VertexOffset));
            }
        }

        private static void Ensure<T>(ref T[] values, int count)
        {
            if (values.Length != count)
            {
                values = new T[count];
            }
        }

        private static T[] Slice<T>(T[] values, int count)
        {
            if (values.Length == count)
            {
                return values;
            }

            var result = new T[count];
            Array.Copy(values, result, count);
            return result;
        }
    }
}
