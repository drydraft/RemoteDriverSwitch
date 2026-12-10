using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace RemoteDriverSwitch
{
    internal static class PortableUpdateTests
    {
        internal static void Register(Action<string, Action> test)
        {
            test("portable update atomically swaps a verified fixture and rolls back launch failure", () =>
                WithFixture((target, staged, originalHash, stagedHash) =>
                {
                    bool attempted = false;
                    try {
                        PortableUpdate.ReplaceAndLaunch(target, staged, originalHash, stagedHash, () =>
                        {
                            attempted = true;
                            if (File.ReadAllText(target) != "new") throw new InvalidOperationException("new fixture was not installed");
                            throw new IOException("injected launch failure");
                        });
                        throw new InvalidOperationException("launch error did not propagate");
                    } catch (IOException error) {
                        if (!attempted || error.Message != "injected launch failure" || File.ReadAllText(target) != "old")
                            throw;
                    }
                }));

            test("portable update refuses a staged file that changes after validation", () =>
                WithFixture((target, staged, originalHash, stagedHash) =>
                {
                    File.WriteAllText(staged, "unexpected");
                    try {
                        PortableUpdate.ReplaceAndLaunch(target, staged, originalHash, stagedHash, () =>
                            { throw new InvalidOperationException("unverified fixture was launched"); });
                    } catch (IOException) {
                        if (File.ReadAllText(target) == "old") return;
                        throw;
                    }
                    throw new InvalidOperationException("changed fixture was accepted");
                }));

            test("post-reboot resume remembers original executable and permits in-place update after verification", () =>
                WithResumeSandbox((dataRoot, targetDir, target) =>
                {
                    var platform = new FakePlatform();
                    var snapshot = new Snapshot { CreatedUtc = "2026-12-10T10:00:00Z", Phase = "Protected" };
                    var resume = new WindowsResume(dataRoot);
                    string pinned = resume.PinExecutable(target);
                    var record = resume.CreateRecord(platform, snapshot, target);
                    if (!string.Equals(record.SourceExecutable, target, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("resume record lost original executable path");

                    string resumePath = Path.Combine(dataRoot, "resume.json");
                    File.WriteAllText(resumePath, new JavaScriptSerializer().Serialize(record), new UTF8Encoding(false));

                    string resolvedBefore = resume.ResolveSourceExecutable(platform, pinned);
                    if (!string.Equals(resolvedBefore, target, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("post-reboot launch did not resolve original executable from resume.json");

                    string reason;
                    if (PortableUpdate.TryCheckAvailable(dataRoot, resolvedBefore, out reason) ||
                        string.IsNullOrEmpty(reason) || reason.IndexOf("重启核验", StringComparison.Ordinal) < 0)
                        throw new InvalidOperationException("pending resume.json did not block update with a clear reason: " + reason);

                    File.WriteAllText(Path.Combine(dataRoot, "last-verification.json"),
                        new JavaScriptSerializer().Serialize(new { CheckedAt = DateTime.UtcNow.ToString("o"), Expected = record }),
                        new UTF8Encoding(false));
                    File.Delete(resumePath);

                    string resolvedAfter = resume.ResolveSourceExecutable(platform, pinned);
                    if (!string.Equals(resolvedAfter, target, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("resolved executable was not recovered from last-verification.json");

                    if (!PortableUpdate.TryCheckAvailable(dataRoot, resolvedAfter, out reason))
                        throw new InvalidOperationException("post-reboot in-place update remained blocked after verification: " + reason);

                    PortableUpdate.ValidateParentImage(pinned, target, PortableUpdate.Digest(target));
                }));

            test("post-reboot update rejects modified target, missing target, and untrusted parent copy", () =>
                WithResumeSandbox((dataRoot, targetDir, target) =>
                {
                    var resume = new WindowsResume(dataRoot);
                    string pinned = resume.PinExecutable(target);
                    string reason;
                    if (PortableUpdate.TryCheckAvailable(dataRoot, pinned, out reason) ||
                        string.IsNullOrEmpty(reason) || reason.IndexOf("重启核验副本", StringComparison.Ordinal) < 0)
                        throw new InvalidOperationException("pinned copy without original path did not report a clear reason: " + reason);

                    string rogue = Path.Combine(targetDir, "rogue.exe");
                    File.Copy(target, rogue, false);
                    bool rogueRejected = false;
                    try { PortableUpdate.ValidateParentImage(rogue, target, PortableUpdate.Digest(target)); }
                    catch (IOException) { rogueRejected = true; }
                    if (!rogueRejected) throw new InvalidOperationException("untrusted parent copy outside pinned directory was accepted");

                    File.WriteAllText(target, "modified-binary-content");
                    bool mismatchRejected = false;
                    try { PortableUpdate.ValidateParentImage(pinned, target, PortableUpdate.Digest(target)); }
                    catch (IOException error) { mismatchRejected = error.Message.IndexOf("已变更", StringComparison.Ordinal) >= 0; }
                    if (!mismatchRejected) throw new InvalidOperationException("hash mismatch between pinned copy and modified target was not rejected");

                    File.Delete(target);
                    if (PortableUpdate.TryCheckAvailable(dataRoot, target, out reason) ||
                        string.IsNullOrEmpty(reason) || reason.IndexOf("找不到原程序文件", StringComparison.Ordinal) < 0)
                        throw new InvalidOperationException("missing target did not report a clear reason: " + reason);
                }));

            test("resume record preserves external target across chained runners and ignores internal paths", () =>
                WithResumeSandbox((dataRoot, targetDir, target) =>
                {
                    var platform = new FakePlatform();
                    var snapshot = new Snapshot { CreatedUtc = "2026-12-10T10:00:00Z", Phase = "Restored" };
                    var resume = new WindowsResume(dataRoot);
                    string pinned = resume.PinExecutable(target);
                    string updateRunner = Path.Combine(Path.Combine(PortableUpdate.UpdateRootPath, "update-0123456789abcdef0123456789abcdef"), "run.exe");

                    var fromPinned = resume.CreateRecord(platform, snapshot, target);
                    if (!string.Equals(fromPinned.SourceExecutable, target, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("external target was not preserved");

                    var internalPinned = resume.CreateRecord(platform, snapshot, pinned);
                    if (internalPinned.SourceExecutable != null)
                        throw new InvalidOperationException("internal pinned path was wrongly recorded as SourceExecutable");

                    var internalRunner = resume.CreateRecord(platform, snapshot, updateRunner);
                    if (internalRunner.SourceExecutable != null)
                        throw new InvalidOperationException("internal update runner path was wrongly recorded as SourceExecutable");

                    string untouched = resume.ResolveSourceExecutable(platform, target);
                    if (!string.Equals(untouched, target, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("direct launch path was altered by resume resolver");
                }));
        }

        private static void WithFixture(Action<string, string, string, string> test)
        {
            var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "rds-test-" + Guid.NewGuid().ToString("N")));
            string target = Path.Combine(directory.FullName, "test.exe");
            string staged = Path.Combine(directory.FullName, "new.exe");
            try {
                File.WriteAllText(target, "old");
                File.WriteAllText(staged, "new");
                test(target, staged, PortableUpdate.Digest(target), PortableUpdate.Digest(staged));
            } finally {
                File.Delete(target);
                File.Delete(staged);
                directory.Delete();
            }
        }

        private static void WithResumeSandbox(Action<string, string, string> test)
        {
            var sandbox = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "rds-resume-test-" + Guid.NewGuid().ToString("N")));
            string dataRoot = Path.Combine(sandbox.FullName, "data");
            string targetDir = Path.Combine(sandbox.FullName, "portable");
            string target = Path.Combine(targetDir, "远控驱动开关.exe");
            string previousRoot = PortableUpdate.TestDataRoot;
            try {
                Directory.CreateDirectory(dataRoot);
                FileStore.SecureDirectory(dataRoot);
                Directory.CreateDirectory(targetDir);
                File.WriteAllText(target, "original-binary-v142");
                PortableUpdate.TestDataRoot = dataRoot;
                test(dataRoot, targetDir, target);
            } finally {
                PortableUpdate.TestDataRoot = previousRoot;
                try { Directory.Delete(sandbox.FullName, true); } catch { }
            }
        }
    }
}
