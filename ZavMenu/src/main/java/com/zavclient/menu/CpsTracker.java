package com.zavclient.menu;

import java.util.ArrayDeque;
import java.util.Deque;

public final class CpsTracker {
    private static final long WINDOW_MS = 1000L;
    private static final Deque<Long> LEFT = new ArrayDeque<>();
    private static final Deque<Long> RIGHT = new ArrayDeque<>();

    private CpsTracker() {
    }

    public static void record(int button, int action) {
        if (action != 1) {
            return;
        }
        long now = System.currentTimeMillis();
        if (button == 0) {
            LEFT.addLast(now);
            prune(LEFT, now);
        } else if (button == 1) {
            RIGHT.addLast(now);
            prune(RIGHT, now);
        }
    }

    public static int left() {
        return count(LEFT);
    }

    public static int right() {
        return count(RIGHT);
    }

    private static int count(Deque<Long> clicks) {
        long now = System.currentTimeMillis();
        prune(clicks, now);
        return clicks.size();
    }

    private static void prune(Deque<Long> clicks, long now) {
        while (!clicks.isEmpty() && now - clicks.peekFirst() > WINDOW_MS) {
            clicks.pollFirst();
        }
    }
}
