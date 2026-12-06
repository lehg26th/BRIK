(function (window, document) {
    'use strict';

    var TOTAL_TESTS = 25;
    var CHARS_PER_TICK = 4;
    var TYPING_INTERVAL = 28;
    var PENDING_DELAY = 700;
    var RUNNING_INTERVAL = 90;
    var TESTS_PER_TICK = 2;

    var SOLUTIONS = {
        cpp: {
            name: 'C++17',
            runtime: '38 ms',
            percentile: 'nhanh hơn 82,5%',
            code: [
                'class Solution {',
                'public:',
                '    vector<int> twoSum(vector<int>& nums, int target) {',
                '        unordered_map<int, int> seen;',
                '        for (int i = 0; i < (int)nums.size(); i++) {',
                '            auto it = seen.find(target - nums[i]);',
                '            if (it != seen.end()) return {it->second, i};',
                '            seen[nums[i]] = i;',
                '        }',
                '        return {};',
                '    }',
                '};'
            ].join('\n')
        },
        python: {
            name: 'Python 3',
            runtime: '52 ms',
            percentile: 'nhanh hơn 64,1%',
            code: [
                'class Solution:',
                '    def twoSum(self, nums: List[int], target: int) -> List[int]:',
                '        seen = {}',
                '        for i, num in enumerate(nums):',
                '            need = target - num',
                '            if need in seen:',
                '                return [seen[need], i]',
                '            seen[num] = i',
                '        return []'
            ].join('\n')
        },
        csharp: {
            name: 'C#',
            runtime: '61 ms',
            percentile: 'nhanh hơn 58,7%',
            code: [
                'public class Solution {',
                '    public int[] TwoSum(int[] nums, int target) {',
                '        var seen = new Dictionary<int, int>();',
                '        for (int i = 0; i < nums.Length; i++) {',
                '            if (seen.TryGetValue(target - nums[i], out int j))',
                '                return new[] { j, i };',
                '            seen[nums[i]] = i;',
                '        }',
                '        return new int[0];',
                '    }',
                '}'
            ].join('\n')
        }
    };

    function escapeHtml(str) {
        return str.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
    }

    function highlight(code) {
        var tokenRegex = /("(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*')|(\b(?:class|public|private|protected|return|for|if|auto|def|in|var|new|out)\b)|(\b(?:Solution|vector|int|unordered_map|List|Dictionary|string|bool|void)\b)|(\b(?:twoSum|TwoSum|find|end|size|enumerate|TryGetValue)\b)|(\b(?:nums|target|seen|it|second|i|j|self|num|need|Length)\b)|(\b\d+\b)|(->|::|[<>&=+\-*\/!:]+)/g;
        var classes = [null, 'tok-str', 'tok-kw', 'tok-type', 'tok-fn', 'tok-param', 'tok-num', 'tok-op'];
        var result = '';
        var lastIdx = 0;
        var m;
        while ((m = tokenRegex.exec(code)) !== null) {
            result += escapeHtml(code.slice(lastIdx, m.index));
            for (var g = 1; g < classes.length; g++) {
                if (m[g]) {
                    result += '<span class="' + classes[g] + '">' + escapeHtml(m[g]) + '</span>';
                    break;
                }
            }
            lastIdx = tokenRegex.lastIndex;
        }
        return result + escapeHtml(code.slice(lastIdx));
    }

    function reducedMotion() {
        if (window.BRIK && window.BRIK.prefersReducedMotion) {
            return window.BRIK.prefersReducedMotion();
        }
        return !!(window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches);
    }

    function initHeroVideo() {
        var video = document.querySelector('.hero__video[data-playback-rate]');
        if (!video) {
            return;
        }
        var rate = parseFloat(video.getAttribute('data-playback-rate'));
        if (!rate || rate <= 0) {
            return;
        }
        function applyRate() {
            video.defaultPlaybackRate = rate;
            video.playbackRate = rate;
        }
        applyRate();
        video.addEventListener('loadedmetadata', applyRate);
        video.addEventListener('play', applyRate);
    }

    function init() {
        initHeroVideo();
        var root = document.getElementById('editorDemo');
        if (!root) {
            return;
        }

        var pre = root.querySelector('.editor__code');
        var codeEl = root.querySelector('[data-role="code"]');
        var status = root.querySelector('.editor__status');
        var testCount = root.querySelector('[data-role="test-count"]');
        var progress = root.querySelector('[data-role="progress"]');
        var langName = root.querySelector('[data-role="lang-name"]');
        var runtime = root.querySelector('[data-role="runtime"]');
        var percentile = root.querySelector('[data-role="percentile"]');
        var replay = root.querySelector('[data-role="replay"]');
        var langButtons = root.querySelectorAll('.editor__lang');

        var currentLang = 'csharp';
        var timers = [];

        function clearTimers() {
            timers.forEach(function (timer) {
                window.clearTimeout(timer);
                window.clearInterval(timer);
            });
            timers = [];
        }

        function setState(state) {
            status.setAttribute('data-state', state);
        }

        function scrollToEnd() {
            pre.scrollTop = pre.scrollHeight;
        }

        function setTests(count) {
            testCount.textContent = String(count);
            progress.style.width = (count / TOTAL_TESTS * 100) + '%';
        }

        function applyLanguage(lang) {
            var solution = SOLUTIONS[lang];
            langName.textContent = solution.name;
            runtime.textContent = solution.runtime;
            percentile.textContent = solution.percentile;

            Array.prototype.forEach.call(langButtons, function (button) {
                var active = button.getAttribute('data-lang') === lang;
                button.classList.toggle('is-active', active);
                button.setAttribute('aria-pressed', active ? 'true' : 'false');
            });
        }

        function showDone() {
            codeEl.innerHTML = highlight(SOLUTIONS[currentLang].code);
            setTests(TOTAL_TESTS);
            setState('done');
            scrollToEnd();
        }

        function runTests() {
            var count = 0;
            setTests(0);
            setState('running');

            var interval = window.setInterval(function () {
                count = Math.min(count + TESTS_PER_TICK, TOTAL_TESTS);
                setTests(count);
                if (count >= TOTAL_TESTS) {
                    window.clearInterval(interval);
                    setState('done');
                }
            }, RUNNING_INTERVAL);
            timers.push(interval);
        }

        function typeCode() {
            var code = SOLUTIONS[currentLang].code;
            var index = 0;
            codeEl.innerHTML = '';
            setTests(0);
            setState('typing');

            var interval = window.setInterval(function () {
                index = Math.min(index + CHARS_PER_TICK, code.length);
                codeEl.innerHTML = highlight(code.slice(0, index));
                scrollToEnd();
                if (index >= code.length) {
                    window.clearInterval(interval);
                    setState('pending');
                    timers.push(window.setTimeout(runTests, PENDING_DELAY));
                }
            }, TYPING_INTERVAL);
            timers.push(interval);
        }

        function start(lang) {
            clearTimers();
            currentLang = lang;
            applyLanguage(lang);

            if (reducedMotion()) {
                showDone();
                return;
            }
            typeCode();
        }

        Array.prototype.forEach.call(langButtons, function (button) {
            button.addEventListener('click', function () {
                start(button.getAttribute('data-lang'));
            });
        });

        replay.addEventListener('click', function () {
            start(currentLang);
        });

        start(currentLang);
    }

    if (window.BRIK && window.BRIK.onReady) {
        window.BRIK.onReady(init);
    } else if (document.readyState !== 'loading') {
        init();
    } else {
        document.addEventListener('DOMContentLoaded', init);
    }
})(window, document);
