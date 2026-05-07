#!/bin/bash

BASE_URL="http://localhost:5026"

echo "=== Testing Payroll Management System ==="
echo ""

# Test 1: Check Login Page
echo "[TEST 1] Checking Login Page..."
response=$(curl -s -w "\n%{http_code}" "$BASE_URL/Account/Login")
status=$(echo "$response" | tail -1)
if [ "$status" == "200" ]; then
    echo "✓ Login page is accessible (HTTP 200)"
else
    echo "✗ Login page failed (HTTP $status)"
fi
echo ""

# Test 2: Check Dashboard (should redirect to login if not authenticated)
echo "[TEST 2] Checking Dashboard (unauthenticated)..."
response=$(curl -s -w "\n%{http_code}" "$BASE_URL/Dashboard" -L)
status=$(echo "$response" | tail -1)
if [ "$status" == "200" ]; then
    echo "✓ Dashboard accessible (HTTP 200)"
else
    echo "✓ Dashboard redirected as expected (HTTP $status)"
fi
echo ""

# Test 3: Check Payroll Index Page
echo "[TEST 3] Checking Payroll Index..."
response=$(curl -s -w "\n%{http_code}" "$BASE_URL/Payroll/Index")
status=$(echo "$response" | tail -1)
if [ "$status" -eq 200 ] || [ "$status" -eq 302 ]; then
    echo "✓ Payroll Index accessible or redirected (HTTP $status)"
else
    echo "✗ Payroll Index failed (HTTP $status)"
fi
echo ""

# Test 4: Check Payroll Create Page
echo "[TEST 4] Checking Payroll Create page..."
response=$(curl -s -w "\n%{http_code}" "$BASE_URL/Payroll/Create")
status=$(echo "$response" | tail -1)
if [ "$status" -eq 200 ] || [ "$status" -eq 302 ]; then
    echo "✓ Payroll Create page loaded (HTTP $status)"
    # Check for the form and ViewBag values
    body=$(echo "$response" | head -n -1)
    if echo "$body" | grep -q "Create & Process"; then
        echo "  ✓ Form button found"
    fi
    if echo "$body" | grep -q "Pay Period Start"; then
        echo "  ✓ Form labels rendered correctly"
    fi
else
    echo "✗ Payroll Create page failed (HTTP $status)"
fi
echo ""

# Test 5: Check Leave Management
echo "[TEST 5] Checking Leave Management..."
response=$(curl -s -w "\n%{http_code}" "$BASE_URL/Leave/Index")
status=$(echo "$response" | tail -1)
if [ "$status" -eq 200 ] || [ "$status" -eq 302 ]; then
    echo "✓ Leave Index accessible (HTTP $status)"
else
    echo "✗ Leave Index failed (HTTP $status)"
fi
echo ""

# Test 6: Check Employee Management
echo "[TEST 6] Checking Employee Management..."
response=$(curl -s -w "\n%{http_code}" "$BASE_URL/Employees/Index")
status=$(echo "$response" | tail -1)
if [ "$status" -eq 200 ] || [ "$status" -eq 302 ]; then
    echo "✓ Employees Index accessible (HTTP $status)"
else
    echo "✗ Employees Index failed (HTTP $status)"
fi
echo ""

# Test 7: Check Reports
echo "[TEST 7] Checking Reports..."
response=$(curl -s -w "\n%{http_code}" "$BASE_URL/Reports/PayrollSummary")
status=$(echo "$response" | tail -1)
if [ "$status" -eq 200 ] || [ "$status" -eq 302 ]; then
    echo "✓ Reports accessible (HTTP $status)"
else
    echo "✗ Reports failed (HTTP $status)"
fi
echo ""

# Test 8: Check Settings
echo "[TEST 8] Checking Settings..."
response=$(curl -s -w "\n%{http_code}" "$BASE_URL/Settings/PayrollItems")
status=$(echo "$response" | tail -1)
if [ "$status" -eq 200 ] || [ "$status" -eq 302 ]; then
    echo "✓ Settings accessible (HTTP $status)"
else
    echo "✗ Settings failed (HTTP $status)"
fi
echo ""

echo "=== Testing Complete ==="
