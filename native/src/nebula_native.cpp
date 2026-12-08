#include <algorithm>
#include <cctype>
#include <cstring>
#include <string>
#include <vector>

#if defined(_WIN32)
#define NEBULA_EXPORT extern "C" __declspec(dllexport)
#else
#define NEBULA_EXPORT extern "C"
#endif

static thread_local std::string normalized_url;

static std::string trim(const std::string& text) {
    std::size_t begin = 0;
    std::size_t end = text.size();
    while (begin < end && std::isspace(static_cast<unsigned char>(text[begin]))) ++begin;
    while (end > begin && std::isspace(static_cast<unsigned char>(text[end - 1]))) --end;
    return text.substr(begin, end - begin);
}

static bool has_scheme(const std::string& text) {
    return text.rfind("http://", 0) == 0 || text.rfind("https://", 0) == 0;
}

NEBULA_EXPORT const char* nebula_normalize_url(const char* input) {
    if (!input) return "";
    std::string text = trim(input);
    if (text.empty()) {
        normalized_url = "about:blank";
        return normalized_url.c_str();
    }

    if (has_scheme(text)) {
        normalized_url = text;
    } else if (text.find('.') != std::string::npos && text.find(' ') == std::string::npos) {
        normalized_url = "https://" + text;
    } else {
        static const std::string bing = "https://www.google.com/search?q=";
        normalized_url = bing;
        for (unsigned char c : text) {
            if (std::isalnum(c) || c == '-' || c == '.' || c == '_' || c == '~') {
                normalized_url.push_back(static_cast<char>(c));
            } else {
                char hex[4];
                std::snprintf(hex, sizeof(hex), "%%%02X", c);
                normalized_url += hex;
            }
        }
    }
    return normalized_url.c_str();
}

NEBULA_EXPORT int nebula_navigation_score(const char* input) {
    if (!input) return 0;
    std::string text(input);
    int score = 0;
    for (char c : text) {
        if (std::isalnum(static_cast<unsigned char>(c))) ++score;
    }
    if (text.rfind("https://", 0) == 0) score += 20;
    if (text.find(".onion") != std::string::npos) score -= 10;
    return score;
}
