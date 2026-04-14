#include <iostream>
#include <fstream>
#include <string>
#include <vector>
#include <cctype>
#include <set>
#include <sstream>

using System.Xml.Linq;
using static System.Runtime.InteropServices.JavaScript.JSType;

class CodeChecker
{
    public:
    void checkFile(const std::string& filename) {
        std::ifstream file(filename);
        if (!file.is_open()) {
            errors_.push_back("Не удалось открыть файл: " + filename);
            return;
        }

std::string line;
int lineNum = 0;
std::string pendingDeclaration; // для многострочных объявлений

while (std::getline(file, line))
{
    ++lineNum;

    // Удаляем комментарии (упрощённо: только // и блоки /**/ не обрабатываем)
    size_t commentPos = line.find("//");
    if (commentPos != std::string::npos)
        line = line.substr(0, commentPos);

    // Убираем лишние пробелы в начале/конце
    line = trim(line);
    if (line.empty()) continue;

    // Если предыдущая строка не закончилась точкой с запятой или фигурной скобкой – объединяем
    if (!pendingDeclaration.empty())
    {
        pendingDeclaration += " " + line;
        if (isCompleteDeclaration(pendingDeclaration))
        {
            processDeclaration(pendingDeclaration, lineNum);
            pendingDeclaration.clear();
        }
    }
    else
    {
        if (isCompleteDeclaration(line))
        {
            processDeclaration(line, lineNum);
        }
        else
        {
            pendingDeclaration = line;
        }
    }
}
if (!pendingDeclaration.empty())
{
    errors_.push_back("Незавершённое объявление в конце файла: " + pendingDeclaration);
}
    }

    void printReport() const {
        if (errors_.empty()) {
            std::cout << "Ошибок не найдено!" << std::endl;
        } else
{
    for (const auto&err : errors_)
                std::cerr << "[ОШИБКА] " << err << std::endl;
}
    }

private:
    std::vector < std::string> errors_;
// База известных типов (можно расширить)
std::set < std::string> knownTypes_ = {
        "int", "char", "short", "long", "float", "double", "bool", "void",
        "unsigned", "signed", "size_t", "ptrdiff_t", "nullptr_t",
        "std::string", "std::vector", "std::map", "std::unique_ptr", "std::shared_ptr"
    };

// Вспомогательные функции
static std::string trim(const std::string& s)
{
    size_t start = s.find_first_not_of(" \t\n\r\f\v");
    if (start == std::string::npos) return "";
    size_t end = s.find_last_not_of(" \t\n\r\f\v");
    return s.substr(start, end - start + 1);
}

static bool isCompleteDeclaration(const std::string& decl)
{
    // Простейшая эвристика: объявление функции закончено, если есть '{' или ';'
    // Для простоты считаем, что если встретили '{' или ';' – объявление завершено.
    // Для прототипов: заканчиваются на ';'
    // Для определений: содержат '{'
    return decl.find('{') != std::string::npos || decl.find(';') != std::string::npos;
}

static bool isCamelCase(const std::string& name)
{
    if (name.empty()) return false;
    if (!std::isalpha(name[0]) || !std::islower(name[0])) return false;
    for (char c : name) {
            if (!std::isalnum(c) && c != '_') return false; // допускаем подчёркивания внутри
        }
        return true;
    }

    static bool isUpperCaseName(const std::string& name)
{
    if (name.empty()) return false;
    for (char c : name) {
            if (!std::isupper(c) && c != '_') return false;
        }
        return true;
    }

    // Парсинг типа: удаляем пробелы, обрабатываем const, *, &, шаблоны (упрощённо)
    static std::string parseType(const std::string& typeStr, std::string& outError)
{
    std::string t = trim(typeStr);
    if (t.empty())
    {
        outError = "пустой тип";
        return "";
    }

    // Разрешаем базовые типы, указатели, ссылки, const, шаблоны вида name<...>
    // Упрощённо: проверим, что тип состоит из букв, цифр, ':', '_', '<', '>', '*', '&', ' ', 'const'
    // и не содержит недопустимых символов.
    for (char c : t) {
            if (!std::isalnum(c) && c != '_' && c != ':' && c != '<' && c != '>' && c != '*' && c != '&' && c != ' ' && c != 'c' && c != 'o' && c != 'n' && c != 's' && c != 't') {
                outError = "недопустимый символ в типе";
return "";
            }
        }
        // Убираем const, *, & для проверки базового имени
        std::string baseType = t;
// Удаляем квалификаторы
baseType = std::regex_replace(baseType, std::regex("\\bconst\\b"), "");
baseType = std::regex_replace(baseType, std::regex("\\*"), "");
baseType = std::regex_replace(baseType, std::regex("&"), "");
baseType = trim(baseType);

// Если осталось что-то похожее на шаблон – извлекаем имя до '<'
size_t templ = baseType.find('<');
if (templ != std::string::npos)
{
    baseType = baseType.substr(0, templ);
    baseType = trim(baseType);
}

if (!baseType.empty() && !std::isalpha(baseType[0]) && baseType[0] != '_')
{
    outError = "имя типа должно начинаться с буквы или подчёркивания";
    return "";
}
return t;
    }

    void processDeclaration(const std::string& decl, int lineNum)
{
    // Ищем объявление функции: возвращаемый_тип имя_функции (параметры)
    // Упрощённое регулярное выражение, но с поддержкой *, &, const в возвращаемом типе и параметрах.
    // Паттерн:
    //   группа1: возвращаемый тип (может содержать const, *, &, пробелы)
    //   группа2: имя функции
    //   группа3: список параметров внутри скобок
    std::regex funcRegex(R"(([\w\s\*&:<>]+?)\s+([a-zA-Z_][a-zA-Z0-9_]*)\s*\(([^)]*)\)\s*(const)?\s*(\{?;?))");
    std::smatch match;
    if (!std::regex_search(decl, match, funcRegex) || match.size() < 4)
    {
        // Не нашли функцию – возможно, это переменная или что-то ещё, игнорируем
        return;
    }

    std::string retType = trim(match[1]);
    std::string funcName = match[2];
    std::string params = match[3];
    bool isConstMethod = (match[4] == "const");

    // 1. Проверка имени функции (camelCase с маленькой буквы)
    if (!isCamelCase(funcName) && !isUpperCaseName(funcName))
    {
        errors_.push_back("Линия " + std::to_string(lineNum) +
                          ": Имя функции '" + funcName + "' должно быть в camelCase с маленькой буквы.");
    }

    // 2. Проверка возвращаемого типа
    std::string retError;
    std::string parsedRet = parseType(retType, retError);
    if (!retError.empty())
    {
        errors_.push_back("Линия " + std::to_string(lineNum) +
                          ": Некорректный возвращаемый тип функции '" + funcName + "': " + retError);
    }
    else if (!isKnownType(parsedRet))
    {
        errors_.push_back("Линия " + std::to_string(lineNum) +
                          ": Возвращаемый тип '" + parsedRet + "' неизвестен (возможно, забыли #include или объявили тип).");
    }

    // 3. Разбор параметров
    if (params.empty()) {
        errors_.push_back("Линия " + std::to_string(lineNum) +
                          ": У функции '" + funcName + "' пустые скобки. Используйте 'void', если параметров нет.");
    } else
    {
        std::vector < std::string> paramList = splitParams(params);
        for (const auto&param : paramList) {
                std::string paramError;
if (!checkParameter(param, paramError))
{
    errors_.push_back("Линия " + std::to_string(lineNum) +
                      ": Ошибка в параметре функции '" + funcName + "': " + paramError);
}
            }
        }

        // 4. Для методов с const – предупреждение (по желанию)
        if (isConstMethod)
{
    // Можем проверить, что функция не меняет поля – в данном анализаторе не реализовано
    // Просто отметим, что const метод найден.
}
    }

    bool isKnownType(const std::string& type) const {
        if (type.empty()) return false;
// Убираем *, &, const для сравнения с базой
std::string base = type;
base = std::regex_replace(base, std::regex("\\*"), "");
base = std::regex_replace(base, std::regex("&"), "");
base = std::regex_replace(base, std::regex("\\bconst\\b"), "");
base = trim(base);
// Если это шаблон, берём имя до '<'
size_t t = base.find('<');
if (t != std::string::npos) base = base.substr(0, t);
base = trim(base);
return knownTypes_.find(base) != knownTypes_.end() ||
       (base.size() > 0 && std::isupper(base[0])); // пользовательские типы часто с большой буквы
    }

    static std::vector<std::string> splitParams(const std::string& params)
{
    std::vector < std::string> result;
    std::stringstream ss(params);
    std::string item;
    int parenLevel = 0;
    std::string current;
    for (char c : params) {
    if (c == '(') ++parenLevel;
    if (c == ')') --parenLevel;
    if (c == ',' && parenLevel == 0)
    {
        result.push_back(trim(current));
        current.clear();
    }
    else
    {
        current += c;
    }
}
if (!current.empty()) result.push_back(trim(current));
return result;
    }

    bool checkParameter(const std::string& param, std::string& outError)
{
    // Параметр может быть вида: тип имя или просто тип (безымянный)
    // Ищем последний идентификатор (имя параметра)
    std::regex paramRegex(R"(([\w\s\*&:<>]+?)\s+([a-zA-Z_][a-zA-Z0-9_]*)\s*$)");
    std::smatch m;
    std::string paramType, paramName;
    if (std::regex_search(param, m, paramRegex) && m.size() >= 3)
    {
        paramType = trim(m[1]);
        paramName = m[2];
    }
    else
    {
        // Нет имени параметра – только тип
        paramType = trim(param);
        paramName = "";
    }

    // Проверяем тип
    std::string typeError;
    std::string parsedType = parseType(paramType, typeError);
    if (!typeError.empty())
    {
        outError = "некорректный тип '" + paramType + "': " + typeError;
        return false;
    }
    if (!isKnownType(parsedType))
    {
        outError = "тип '" + parsedType + "' неизвестен";
        return false;
    }

    // Если имя параметра есть – проверяем стиль именования (camelCase с маленькой буквы)
    if (!paramName.empty() && !isCamelCase(paramName))
    {
        outError = "имя параметра '" + paramName + "' должно быть в camelCase с маленькой буквы";
        return false;
    }
    return true;
}
};

int main()
{
    CodeChecker checker;
    checker.checkFile("main.cpp");
    checker.printReport();
    return 0;
}