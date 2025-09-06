````markdown
# Bik Programming Language

## Overview
Bik is a lightweight interpreted programming language designed for educational purposes, creative coding, and text-based graphics. It focuses on simplicity, using single-line commands, custom functions, and minimal syntax for rapid prototyping.

---

## Features
- Simple syntax with single-line command execution.
- Function definitions with up to 16 parameters.
- 2D and 3D shape drawing using `printRaw()` for precise control.
- Text drawing with customizable characters.
- Arrays, dictionaries, and basic arithmetic operations.
- Control structures: `if`, `while`, `for`.
- Easy-to-read function calls and variable handling.

---
````
## Syntax

### Variables
Data Types

- Numbers: 123, 3.14
- Strings: "hello"
- Boolean: true, false
- No arrays by default, use multiple variables or function parameters.
```bik
x = 5
y = "Hello"
````


### Functions

Define functions with one to sixteen parameters:

```bik
function drawSquare(size, char)
{
    i = 0
    while (i < size)
    {
        j = 0
        while (j < size)
        {
            printRaw(char)
            j = j + 1
        }
        print("")
        i = i + 1
    }
}
```

Call functions:

```bik
drawSquare(5, "*")
```

---

### Control Structures

#### If Statement

```bik
if (x > 5)
{
    print("x is greater than 5")
}
```

#### While Loop

```bik
i = 0
while (i < 10)
{
    print(i)
    i = i + 1
}
```

---

### Data Structures

#### Arrays (IN FUTURE!!!)

```bik
arr = [1, 2, 3, 4]
```

#### Dictionaries

```bik
dict = {name: "Bik", version: 1.0}
```

---

### Drawing *(Needs to be "2d" packedge instaled)

#### 2D Shapes

* **Square**

```bik
drawSquare(size, char)
```

* **Rectangle**

```bik
drawRect(width, height, char)
```

* **Triangle**

```bik
drawTriangle(height, char)
```

#### Text Drawing *(Needs to be "text" packedge instaled)

```bik
drawText(letter, char)
```

Supports letters A-Z using custom character patterns.

---

## Examples

### Draw a Square

```bik
drawSquare(5, "#")
```

### Draw Letter A

```bik
drawText("A", "*")
```

### Loop Example

```bik
i = 0
while (i < 3)
{
    drawText("B", "#")
    i = i + 1
}
```

---

## Notes

* All functions must use `printRaw()` for character-level output.
* Each command is typically a single line.
* Functions support up to 16 parameters.
* Designed for terminal or console environments.

---
```
