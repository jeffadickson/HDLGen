`timescale 1ns/1ps
module hdlgen_fir_demo_tb;
    reg clk = 0;
    reg rst = 1;
    reg in_valid = 0;
    reg signed [15:0] x = 0;
    wire out_valid;
    wire signed [31:0] y;
    always #5 clk = ~clk;
    hdlgen_fir_demo dut (.clk(clk), .rst(rst), .in_valid(in_valid), .x(x), .out_valid(out_valid), .y(y));
    integer errors = 0;
    task step;
        input signed [15:0] xv;
        input signed [31:0] exp;
        begin
            @(negedge clk); in_valid = 1; x = xv;
            @(posedge clk); #1;
            if (!out_valid || y !== exp) begin
                $display("FAIL: x=%0d y=%0d expected=%0d valid=%0d", xv, y, exp, out_valid);
                errors = errors + 1;
            end
        end
    endtask
    initial begin
        repeat (2) @(posedge clk);
        rst = 0;
        step(1, -3);
        step(0, 7);
        step(0, 15);
        step(0, 23);
        step(0, 15);
        step(0, 7);
        step(5, -18);
        step(-3, 44);
        step(12, 18);
        step(-7, 175);
        step(4, 125);
        step(2, 183);
        step(-1, 60);
        step(0, 103);
        step(0, 6);
        step(0, 56);
        if (errors == 0) $display("PASS: hdlgen_fir_demo (16 samples)");
        else begin $display("FAIL: %0d errors", errors); $fatal(1); end
        $finish;
    end
endmodule
