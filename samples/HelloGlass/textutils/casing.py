def shout(text):
    """Upper-case and decorate text."""
    words = [w.upper() for w in text.split()]
    return ">>> " + " ".join(words) + " <<<"


def whisper(text):
    return text.lower()
