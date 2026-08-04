#if DUINATIVE_UNITY_STUBS
using System;

namespace UnityEngine
{
    public class Object
    {
        public static void DontDestroyOnLoad(Object target) { }
    }
    public class Component : Object { }
    public class Behaviour : Component { public bool enabled { get; set; } }
    public class MonoBehaviour : Behaviour { }
    public class GameObject : Object
    {
        public GameObject(string name) { }
        public T AddComponent<T>() where T : Component, new() => new T();
    }
    public static class Screen { public static int width => 1920; public static int height => 1080; }
    public static class Time { public static float unscaledDeltaTime => 1f / 60f; }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x=x; this.y=y; } }
    public struct Vector3 { public float x,y,z; public Vector3(float x,float y,float z) { this.x=x;this.y=y;this.z=z; } }
    public struct Color32 { public byte r,g,b,a; public Color32(byte r,byte g,byte b,byte a){this.r=r;this.g=g;this.b=b;this.a=a;} }
    public struct Rect { public Rect(float x,float y,float w,float h){} }
    public struct Matrix4x4 { public static Matrix4x4 identity => default; public static Matrix4x4 Ortho(float l,float r,float b,float t,float n,float f)=>default; }
    public enum KeyCode { F8, Tab, LeftArrow, RightArrow, UpArrow, DownArrow, Return, Escape, Backspace, Delete, Home, End, LeftControl, RightControl, LeftShift, RightShift, LeftAlt, RightAlt, LeftWindows, RightWindows, A, C, V, X, Y, Z }
    public static class Input
    {
        public static Vector3 mousePosition => default;
        public static Vector2 mouseScrollDelta => default;
        public static string inputString => "";
        public static bool GetMouseButtonDown(int i)=>false;
        public static bool GetMouseButtonUp(int i)=>false;
        public static bool GetKeyDown(KeyCode key)=>false;
        public static bool GetKeyUp(KeyCode key)=>false;
        public static bool GetKey(KeyCode key)=>false;
    }
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Clamp }
    public enum FilterMode { Bilinear }
    public class Texture : Object { }
    public class Texture2D : Texture
    {
        public Texture2D(int w,int h,TextureFormat f,bool m,bool l){}
        public TextureWrapMode wrapMode { get; set; }
        public FilterMode filterMode { get; set; }
        public void LoadRawTextureData(byte[] data){}
        public void Apply(bool updateMipmaps=false,bool makeNoLongerReadable=false){}
    }
    public class Shader : Object { public static Shader Find(string name)=>new Shader(); }
    public class Material : Object { public Material(Shader shader){} public Texture mainTexture { get; set; } = null!; }
    public class MaterialPropertyBlock { }
    public enum MeshTopology { Triangles }
    public class Mesh : Object
    {
        public string name { get; set; }="";
        public bool MarkDynamic()=>true;
        public void Clear(bool keepVertexLayout=false){}
        public Vector3[] vertices { get; set; }=Array.Empty<Vector3>();
        public Vector2[] uv { get; set; }=Array.Empty<Vector2>();
        public Color32[] colors32 { get; set; }=Array.Empty<Color32>();
        public int subMeshCount { get; set; }
        public void SetIndices(int[] values,int start,int length,MeshTopology topology,int submesh,bool calculateBounds,int baseVertex){}
    }
    public class Camera : Behaviour
    {
        public static event Action<Camera>? onPreCull;
        public void AddCommandBuffer(Rendering.CameraEvent e, Rendering.CommandBuffer b){}
        public void RemoveCommandBuffer(Rendering.CameraEvent e, Rendering.CommandBuffer b){}
    }
    public static class Debug { public static void Log(object message){} public static void LogException(Exception e){} }
}
namespace UnityEngine.Rendering
{
    using UnityEngine;
    public enum CameraEvent { AfterEverything }
    public class CommandBuffer : IDisposable
    {
        public string name { get; set; }="";
        public void Clear(){}
        public void SetViewProjectionMatrices(Matrix4x4 v,Matrix4x4 p){}
        public void EnableScissorRect(Rect r){}
        public void DisableScissorRect(){}
        public void DrawMesh(Mesh m,Matrix4x4 x,Material mat,int submesh,int pass,MaterialPropertyBlock props){}
        public void Dispose(){}
    }
    public static class GraphicsSettings { public static object? currentRenderPipeline => null; }
}
#endif
