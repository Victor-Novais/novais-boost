import json
from pathlib import Path

from playwright.sync_api import sync_playwright


def main() -> None:
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch(headless=True)
        page = browser.new_page(viewport={"width": 1280, "height": 900})
        page.route(
            "**/api/me",
            lambda route: route.fulfill(
                status=200,
                content_type="application/json",
                body=json.dumps({"email": "operator@example.invalid", "csrfToken": "a" * 43}),
            ),
        )
        page.route(
            "**/api/filter-options",
            lambda route: route.fulfill(
                status=200,
                content_type="application/json",
                body=json.dumps({"versions": ["0.1.0-test"], "hardware": ["amd/nvidia"], "windows": ["26100"]}),
            ),
        )
        page.route(
            "**/api/overview*",
            lambda route: route.fulfill(
                status=200,
                content_type="application/json",
                body=json.dumps({
                    "statistics": {
                        "totalReports": 10000,
                        "delayedReports": 1200,
                        "activePcs": 12,
                        "runs7Days": 1400,
                        "runs30Days": 4300,
                        "appliedAndVerified": 800,
                        "appliedUnverified": 25,
                        "failedTweaks": 12,
                        "averageHealthBefore": 72.4,
                        "averageHealthAfter": 81.8,
                        "medianGain": 1.2,
                        "activity": [{"day": "2026-12-16", "reports": 10000}],
                    },
                    "alerts": [],
                }),
            ),
        )
        page.route(
            "**/api/runs**",
            lambda route: route.fulfill(
                status=200,
                content_type="application/json",
                body=json.dumps({
                    "items": [{
                        "id": "9ef1d66c-6f43-48d8-830b-a87000000001",
                        "installationId": "f00d0000-0000-4000-8000-000000000001",
                        "startedAt": "2026-12-16T11:02:18Z",
                        "receivedAt": "2026-12-16T11:05:21Z",
                        "pcName": "PC de teste",
                        "appVersion": "0.1.0-test",
                        "mode": "apply",
                        "level": "safe",
                        "hardwareClass": "amd/nvidia",
                        "cpu": "AMD Ryzen de teste",
                        "gpu": "NVIDIA RTX de teste",
                        "windowsVersion": "Windows 11",
                        "windowsBuild": "26100",
                        "healthBefore": 70,
                        "healthAfter": 80,
                        "gainIndex": 1.2,
                        "appliedTweaks": 8,
                        "tweakCount": 8,
                        "failedTweaks": 0,
                    }],
                    "nextCursor": None,
                    "totalCount": 10000,
                }),
            ),
        )
        page.goto("http://localhost:5173/?period=90d", wait_until="networkidle")
        assert page.get_by_role("heading", name="Visão geral").is_visible()
        assert page.get_by_text("10.000 execuções no recorte aplicado").is_visible()

        axe_path = Path(__file__).parents[1] / "node_modules" / "axe-core" / "axe.min.js"
        page.add_script_tag(path=str(axe_path))
        desktop_violations = page.evaluate(
            "async () => (await axe.run(document)).violations.filter(item => ['serious', 'critical'].includes(item.impact)).map(item => ({ id: item.id, nodes: item.nodes.map(node => ({ target: node.target, summary: node.failureSummary })) }))"
        )
        if desktop_violations:
            print(json.dumps({"desktop_violations": desktop_violations}, ensure_ascii=False))
        assert desktop_violations == [], desktop_violations
        desktop_width = page.evaluate("document.documentElement.scrollWidth")
        assert desktop_width <= 1280, desktop_width

        page.set_viewport_size({"width": 390, "height": 844})
        page.reload(wait_until="domcontentloaded")
        page.get_by_role("heading", name="Visão geral").wait_for()
        page.add_script_tag(path=str(axe_path))
        mobile_violations = page.evaluate(
            "async () => (await axe.run(document)).violations.filter(item => ['serious', 'critical'].includes(item.impact)).map(item => ({ id: item.id, nodes: item.nodes.map(node => ({ target: node.target, summary: node.failureSummary })) }))"
        )
        if mobile_violations:
            print(json.dumps({"mobile_violations": mobile_violations}, ensure_ascii=False))
        assert mobile_violations == [], mobile_violations
        mobile_width = page.evaluate("document.documentElement.scrollWidth")
        assert mobile_width <= 390, mobile_width

        page.get_by_role("combobox", name="Período").click()
        page.get_by_role("option", name="Período personalizado").click()
        page.get_by_label("Data inicial").fill("2026-12-15")
        page.get_by_label("Data final").fill("2026-12-16")
        assert "from=2026-12-15" in page.url
        assert "to=2026-12-16" in page.url

        print(json.dumps({
            "desktop_axe_serious_or_critical": desktop_violations,
            "mobile_axe_serious_or_critical": mobile_violations,
            "desktop_scroll_width": desktop_width,
            "mobile_scroll_width": mobile_width,
        }, ensure_ascii=False))
        browser.close()


if __name__ == "__main__":
    main()
