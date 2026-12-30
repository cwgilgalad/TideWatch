"""Used by the tests: a provider override must never leave this computer."""
import os
def refuses(http_util):
    os.environ["X_BASE_FOR_TESTS"] = "https://example.com"
    try: http_util.test_base("X_BASE_FOR_TESTS", "https://real")
    except SystemExit: return True
    return False
