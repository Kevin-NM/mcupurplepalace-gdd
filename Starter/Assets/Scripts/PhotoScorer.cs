using UnityEngine;

public enum PhotoFault { None, NoSubject, OutOfFrame, Blocked }

public readonly struct PhotoScore
{
    public readonly PhotoFault Fault;
    public readonly int Composition, Size, Moment, Atmosphere;
    public readonly string Comment;
    public int Base => Composition + Size + Moment;
    public int Total => Mathf.Min(1000, Base + Atmosphere);
    public PhotoScore(PhotoFault fault, int composition, int size, int moment, int atmosphere, string comment)
    {
        Fault = fault;
        Composition = composition;
        Size = size;
        Moment = moment;
        Atmosphere = atmosphere;
        Comment = comment;
    }
}

public static class PhotoScorer
{
    public const int AtmosphereBonus = 50;
    public static int CompositionPoints(Vector2 viewportCentre) =>
        Mathf.RoundToInt(250f * Mathf.Clamp01(1f - Vector2.Distance(viewportCentre, Vector2.one * .5f) / .5f));
    public static int SizePoints(float height) =>
        Mathf.RoundToInt(250f * Mathf.Clamp01(height < .30f ? (height - .10f) / .20f : height <= .65f ? 1f : (1f - height) / .35f));

    private static PhotoScore Fail(PhotoFault fault, string comment) => new(fault, 0, 0, 0, 0, comment);

    public static PhotoScore Evaluate(Camera camera, PhotoSubject[] subjects, LayerMask blockers, bool weatherKnown)
    {
        if (subjects == null || subjects.Length == 0)
            return Fail(PhotoFault.NoSubject, "請先選擇拍攝主角");
        var origin = camera.transform.position;
        bool blocked = false;
        PhotoSubject idle = null;
        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        foreach (var subject in subjects)
        {
            var bounds = subject.WorldBounds;
            var center = camera.WorldToViewportPoint(bounds.center);
            if (center.z <= 0f || center.x < .05f || center.x > .95f || center.y < .05f || center.y > .95f)
                return Fail(PhotoFault.OutOfFrame, $"把《{subject.displayName}》放進框裡");
            if (Physics.Linecast(origin, bounds.center, out var hit, blockers, QueryTriggerInteraction.Ignore)
                && !subject.Owns(hit.collider)) blocked = true;
            if (!subject.IsPerforming) idle = subject;
            // Project each subject separately to avoid counting empty corners between actors.
            for (int i = 0; i < 8; i++)
            {
                var sign = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                Vector2 point = camera.WorldToViewportPoint(bounds.center + Vector3.Scale(bounds.extents, sign));
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
        }
        if (blocked) return Fail(PhotoFault.Blocked, "前面有東西擋住，換個角度");
        float height = max.y - min.y;
        int composition = CompositionPoints((min + max) * .5f);
        string hint = !idle ? null : subjects.Length > 1 ? "啟動總控台，等三位主角一起演出" : idle.Hint ?? idle.idleHint;
        if (string.IsNullOrEmpty(hint))
            hint = height < .3f ? "再靠近或放大一點" : height > .65f ? "退後或縮小一點" :
                composition < 200 ? "把主角移到畫面中央" : "奇蹟快門！";
        return new PhotoScore(PhotoFault.None, composition, SizePoints(height), idle ? 0 : 500,
            weatherKnown ? AtmosphereBonus : 0, hint);
    }
}
