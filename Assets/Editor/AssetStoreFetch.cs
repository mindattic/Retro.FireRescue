// Batch-mode helper for fetching the owner's Asset Store purchases without the Package Manager window.
// Unity has no public API for this, so it drives the Package Manager's internal services by reflection.
// Run without -quit; it exits by itself:
//   Unity -batchmode -projectPath . -executeMethod FireRescue.EditorTools.AssetStoreFetch.Run -fetchQuery "city people"
// It waits for the Hub sign-in, lists matching purchases (Logs/assetstore-purchases.txt), downloads each
// into the normal Asset Store cache, logs every .unitypackage path, and exits (0 = all downloaded).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace FireRescue.EditorTools
{
    public static class AssetStoreFetch
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        static readonly Assembly Ed = typeof(Editor).Assembly;
        static double start;
        static string query = "city people";
        static string stage = "login";
        static readonly List<long> pending = new List<long>();
        static readonly List<long> active = new List<long>();
        static object restApi, dlManager;
        static bool purchasesRequested;
        static int failures, retries;
        static double retryAt;

        static void Log(string s) { Debug.Log("[fetch] " + s); }

        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-fetchQuery");
            if (i >= 0 && i + 1 < args.Length) query = args[i + 1];
            start = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            Log("waiting for sign-in, query '" + query + "'");
        }

        static void Exit(int code) { EditorApplication.update -= Tick; Log("exit " + code); EditorApplication.Exit(code); }

        static object Resolve(string typeName)
        {
            var sc = Ed.GetType("UnityEditor.PackageManager.UI.Internal.ServicesContainer");
            var inst = sc.GetProperty("instance", All)?.GetValue(null) ?? sc.GetField("instance", All)?.GetValue(null)
                       ?? sc.BaseType?.GetProperty("instance", All)?.GetValue(null);
            var t = Ed.GetType("UnityEditor.PackageManager.UI.Internal." + typeName);
            var m = sc.GetMethods(All).First(x => x.Name == "Resolve" && x.IsGenericMethodDefinition);
            return m.MakeGenericMethod(t).Invoke(inst, null);
        }

        static void Tick()
        {
            double t = EditorApplication.timeSinceStartup - start;
            try
            {
                if (stage == "login")
                {
                    var uc = Ed.GetType("UnityEditor.Connect.UnityConnect");
                    var inst = uc.GetProperty("instance", All).GetValue(null);
                    bool loggedIn = (bool)uc.GetProperty("loggedIn", All).GetValue(inst);
                    if (!loggedIn)
                    {
                        if (t > 180) { Log("never signed in (open Unity Hub and sign in)"); Exit(2); }
                        return;
                    }
                    Log("signed in after " + t.ToString("0") + " s");
                    restApi = Resolve("AssetStoreRestAPI");
                    dlManager = Resolve("AssetStoreDownloadManager");
                    stage = "list";
                }
                if (stage == "list" && !purchasesRequested && EditorApplication.timeSinceStartup >= retryAt)
                {
                    purchasesRequested = true;
                    RequestPurchases();
                }
                if (stage == "download")
                {
                    if (active.Count == 0 && pending.Count > 0)
                    {
                        long id = pending[0]; pending.RemoveAt(0);
                        active.Add(id);
                        Log("download " + id);
                        dlManager.GetType().GetMethod("Download", All, null, new[] { typeof(long) }, null).Invoke(dlManager, new object[] { id });
                    }
                    if (active.Count > 0)
                    {
                        long id = active[0];
                        var op = dlManager.GetType().GetMethod("GetDownloadOperation", All).Invoke(dlManager, new object[] { (long?)id });
                        if (op == null) { /* finished and removed */ active.Clear(); ReportFile(id, null); }
                        else
                        {
                            var opT = op.GetType();
                            bool inProgress = (bool)opT.GetProperty("isInProgress", All).GetValue(op);
                            var state = opT.GetProperty("state", All).GetValue(op).ToString();
                            if (!inProgress && state != "None" && state != "Connecting" && state != "Downloading" && state != "Decrypting")
                            {
                                string err = opT.GetProperty("errorMessage", All).GetValue(op) as string;
                                Log("product " + id + " state " + state + (string.IsNullOrEmpty(err) ? "" : " error: " + err));
                                if (state != "Completed") failures++;
                                active.Clear(); ReportFile(id, op);
                            }
                            else if ((int)t % 10 == 0) Log("  " + id + " " + state + " " + ((float)opT.GetProperty("progressPercentage", All).GetValue(op) * 100f).ToString("0") + "%");
                        }
                    }
                    if (active.Count == 0 && pending.Count == 0) { Exit(failures == 0 ? 0 : 3); return; }
                }
                if (t > 1800) { Log("timed out in stage " + stage); Exit(4); }
            }
            catch (Exception e) { Log("error in " + stage + ": " + (e.InnerException ?? e)); Exit(5); }
        }

        static void ReportFile(long id, object op)
        {
            if (op != null)
            {
                var info = op.GetType().GetProperty("downloadInfo", All)?.GetValue(op);
                var dest = info?.GetType().GetProperty("destination", All)?.GetValue(info) as string[];
                if (dest != null) Log("product " + id + " destination " + string.Join("/", dest));
                var path = op.GetType().GetProperty("packageNewPath", All)?.GetValue(op) as string;
                if (!string.IsNullOrEmpty(path)) Log("product " + id + " file " + path);
            }
        }

        // --- purchases ---
        static void RequestPurchases()
        {
            var argsT = Ed.GetType("UnityEditor.PackageManager.UI.Internal.PurchasesQueryArgs");
            object qa = null;
            foreach (var c in argsT.GetConstructors(All).OrderByDescending(c => c.GetParameters().Length))
            {
                Log("PurchasesQueryArgs ctor(" + string.Join(", ", c.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)) + ")");
            }
            var ctor = argsT.GetConstructors(All).OrderByDescending(c => c.GetParameters().Length).First();
            var vals = ctor.GetParameters().Select(p =>
            {
                string n = p.Name.ToLowerInvariant();
                if (n.Contains("limit")) return (object)500;
                if (n.Contains("search")) return (object)"";
                if (p.HasDefaultValue) return p.DefaultValue;
                return p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null;
            }).ToArray();
            qa = ctor.Invoke(vals);
            var get = restApi.GetType().GetMethod("GetPurchases", All);
            var ps = get.GetParameters();
            var ok = MakeAction(ps[1].ParameterType, OnPurchases);
            var bad = MakeAction(ps[2].ParameterType, o => { string msg = Get(o, "message") as string; Log("purchases error: " + msg); if (++retries < 24) { retryAt = EditorApplication.timeSinceStartup + 5; purchasesRequested = false; } else Exit(6); });
            get.Invoke(restApi, new[] { qa, ok, bad });
            Log("purchases requested");
        }

        static void OnPurchases(object result)
        {
            var sb = new StringBuilder();
            var items = FindList(result);
            Log("purchases: " + (items?.Count ?? -1));
            foreach (var it in items ?? new List<object>())
            {
                long id = Convert.ToInt64(Get(it, "productId") ?? 0);
                string name = (Get(it, "displayName") ?? Get(it, "name") ?? "")?.ToString();
                sb.AppendLine(id + "\t" + name);
                if (name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 && id != 0) pending.Add(id);
            }
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/assetstore-purchases.txt", sb.ToString());
            if (items == null) Log("raw: " + Dump(result, 3));
            Log("matching '" + query + "': " + string.Join(", ", pending));
            if (pending.Count == 0) { Exit(7); return; }
            stage = "download";
        }

        static List<object> FindList(object o)
        {
            if (o == null) return null;
            foreach (var f in o.GetType().GetFields(All).Cast<MemberInfo>().Concat(o.GetType().GetProperties(All).Where(p => p.GetIndexParameters().Length == 0)))
            {
                object v = f is FieldInfo fi ? fi.GetValue(o) : ((PropertyInfo)f).GetValue(o);
                if (v is IEnumerable e && !(v is string) && !(v is IDictionary)) return e.Cast<object>().ToList();
            }
            return null;
        }

        static object Get(object o, string name)
        {
            var t = o.GetType();
            var p = t.GetProperty(name, All); if (p != null) return p.GetValue(o);
            var f = t.GetField(name, All) ?? t.GetField("m_" + char.ToUpper(name[0]) + name.Substring(1), All) ?? t.GetField("m_" + name, All);
            return f?.GetValue(o);
        }

        static string Dump(object o, int depth)
        {
            if (o == null) return "null";
            if (o is string || o.GetType().IsPrimitive || depth <= 0) return o.ToString();
            if (o is IDictionary d) return "{" + string.Join(", ", d.Keys.Cast<object>().Select(k => k + ": " + Dump(d[k], depth - 1))) + "}";
            if (o is IEnumerable e) return "[" + string.Join(", ", e.Cast<object>().Take(50).Select(x => Dump(x, depth - 1))) + "]";
            return o.GetType().Name + "{" + string.Join(", ", o.GetType().GetFields(All).Select(f => f.Name + "=" + Dump(f.GetValue(o), depth - 1))) + "}";
        }

        // Builds an Action<T> for an arbitrary T that forwards to an Action<object>.
        static Delegate MakeAction(Type actionType, Action<object> body)
        {
            var arg = actionType.GetGenericArguments()[0];
            var m = typeof(AssetStoreFetch).GetMethod(nameof(Wrap), All).MakeGenericMethod(arg);
            return (Delegate)m.Invoke(null, new object[] { body });
        }
        static Action<T> Wrap<T>(Action<object> body) => x => { try { body(x); } catch (Exception e) { Log("callback error: " + e); Exit(8); } };
    }
}
